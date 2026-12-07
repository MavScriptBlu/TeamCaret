using CCOS.Data;
using CCOS.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CCOS.Api.Tests;

/// <summary>
/// The sample logins have to open with whatever SampleAccounts:Password says right now, not
/// whatever it said the day they got made. That mismatch is what locked everybody out of the
/// Azure demo site, so these tests run the seeder twice with two different passwords.
/// </summary>
public class DevelopmentDataTests : IAsyncLifetime
{
    // ---- Test passwords ----
    // Fresh random ones each run (same trick as AccessRulesTests), so Codacy never finds a
    // password sitting in the code.
    private static readonly string FirstSecret = $"F{Guid.NewGuid():N}!a1";
    private static readonly string SecondSecret = $"S{Guid.NewGuid():N}!b2";

    /// <summary>One in-memory SQLite database, kept open so it lives for the whole test.</summary>
    private SqliteConnection _connection = null!;

    /// <summary>Opens the in-memory database before each test.</summary>
    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
    }

    /// <summary>Closes the database, which throws the whole thing away.</summary>
    public async Task DisposeAsync() => await _connection.DisposeAsync();

    /// <summary>
    /// Builds just enough of the app for the seeder: the database, the settings (with the given
    /// sample password) and logging.
    /// </summary>
    private ServiceProvider BuildServices(string sampleAccountSecret)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        services.AddLogging();

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [DevelopmentData.SampleAccountsSettingKey] = sampleAccountSecret,
            })
            .Build();
        services.AddSingleton(configuration);

        return services.BuildServiceProvider();
    }

    /// <summary>Runs the seeder the same way the API does on startup, with the given password set.</summary>
    private async Task SeedWithAsync(string sampleAccountSecret)
    {
        await using ServiceProvider services = BuildServices(sampleAccountSecret);
        await DevelopmentData.EnsureCreatedAndSeededAsync(services, useLocalDatabase: true);
    }

    /// <summary>Reads one login straight from the database, skipping EF's cache.</summary>
    private async Task<AppUser> FindLoginAsync(string email)
    {
        await using ServiceProvider services = BuildServices(FirstSecret);
        using IServiceScope scope = services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.Users.AsNoTracking().SingleAsync(user => user.NormalizedEmail == email.ToUpperInvariant());
    }

    /// <summary>True when the saved hash opens with the given password.</summary>
    private static bool PasswordOpens(AppUser login, string password) =>
        new PasswordHasher<AppUser>().VerifyHashedPassword(login, login.PasswordHash!, password)
            != PasswordVerificationResult.Failed;

    [Theory]
    [InlineData("officer@ccos.test")]
    [InlineData("member@ccos.test")]
    [InlineData("guest@ccos.test")]
    [InlineData("advisor@ccos.test")]
    public async Task ChangedSetting_SampleLoginsOpenWithTheNewPassword(string email)
    {
        await SeedWithAsync(FirstSecret);
        await SeedWithAsync(SecondSecret);

        AppUser login = await FindLoginAsync(email);

        Assert.True(PasswordOpens(login, SecondSecret));
        Assert.False(PasswordOpens(login, FirstSecret));
    }

    [Fact]
    public async Task ChangedSetting_ClearsFailedTriesAndLockout()
    {
        await SeedWithAsync(FirstSecret);

        // Act like somebody already burned through a few wrong tries and got locked out.
        await using (ServiceProvider services = BuildServices(FirstSecret))
        {
            using IServiceScope scope = services.CreateScope();
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            AppUser officer = await db.Users.SingleAsync(user => user.NormalizedEmail == "OFFICER@CCOS.TEST");
            officer.AccessFailedCount = 4;
            officer.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5);
            await db.SaveChangesAsync();
        }

        await SeedWithAsync(SecondSecret);

        AppUser fixedOfficer = await FindLoginAsync("officer@ccos.test");
        Assert.Equal(0, fixedOfficer.AccessFailedCount);
        Assert.Null(fixedOfficer.LockoutEnd);
    }

    [Fact]
    public async Task SameSetting_RestartLeavesTheLoginsAlone()
    {
        await SeedWithAsync(FirstSecret);
        AppUser before = await FindLoginAsync("officer@ccos.test");

        await SeedWithAsync(FirstSecret);
        AppUser after = await FindLoginAsync("officer@ccos.test");

        // Nothing changed, so the hash and the security stamp are exactly the same as before.
        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);
    }

    [Fact]
    public async Task ChangedSetting_RealAccountsAreNeverTouched()
    {
        await SeedWithAsync(FirstSecret);

        // A real person who happens to use the same password as the sample logins.
        string realPersonHash;
        await using (ServiceProvider services = BuildServices(FirstSecret))
        {
            using IServiceScope scope = services.CreateScope();
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Customer realCustomer = new Customer { FirstName = "Real", LastName = "Person" };
            db.Customers.Add(realCustomer);
            await db.SaveChangesAsync();

            AppUser realPerson = new AppUser
            {
                UserName = "real.person@example.com",
                NormalizedUserName = "REAL.PERSON@EXAMPLE.COM",
                Email = "real.person@example.com",
                NormalizedEmail = "REAL.PERSON@EXAMPLE.COM",
                SecurityStamp = Guid.NewGuid().ToString(),
                CustomerId = realCustomer.CustomerId,
            };
            realPerson.PasswordHash = new PasswordHasher<AppUser>().HashPassword(realPerson, FirstSecret);
            realPersonHash = realPerson.PasswordHash;
            db.Users.Add(realPerson);
            await db.SaveChangesAsync();
        }

        await SeedWithAsync(SecondSecret);

        AppUser afterSync = await FindLoginAsync("real.person@example.com");
        Assert.Equal(realPersonHash, afterSync.PasswordHash);
    }
}
