using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Shared;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CCOS.Api.Tests;

/// <summary>
/// RSVP and Cancel RSVP (CAR-94) against real PostgreSQL, sent many times at the same moment (a
/// double click or several tabs): the person ends up with one ticket, and canceling gives the
/// seat back once. SQLite runs one write at a time, so only PostgreSQL can show the race is handled.
/// </summary>
public sealed class RsvpPostgresTests(
    WebApplicationFactory<Program> factory,
    PostgresApiTestFixture postgres) : IClassFixture<WebApplicationFactory<Program>>,
    IClassFixture<PostgresApiTestFixture>, IAsyncLifetime
{
    // A fresh random password each run, so no credential is ever written in the code.
    private static readonly string TestSecret = $"T{Guid.NewGuid():N}!a1";

    // How many requests hit the endpoint at the same moment.
    private const int RacingRequests = 10;

    // Seats other people already hold, so a seat given back twice would show.
    private const int SeatsAlreadySold = 5;

    private WebApplicationFactory<Program> _testFactory = null!;
    private int _eventId;

    public async Task InitializeAsync()
    {
        _testFactory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Testing", "true");
            builder.ConfigureTestServices(services =>
                services.AddDbContext<AppDbContext>(options => options.UseNpgsql(postgres.ConnectionString)));
        });

        using IServiceScope scope = _testFactory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();

        Venue venue = new() { Name = $"RSVP Venue {Guid.NewGuid():N}", Capacity = 100 };
        DateTime startsAt = DateTime.UtcNow.AddDays(10);
        Event studyNight = new()
        {
            Venue = venue,
            Name = "Study Night",
            StartsAtUtc = startsAt,
            EndsAtUtc = startsAt.AddHours(2),
            TicketCapacity = 30,
            TicketsSold = SeatsAlreadySold,
        };
        TicketType free = new() { Event = studyNight, Category = "Tickets", Name = "General", Price = 0m, MemberPrice = 0m, StockQuantity = 0 };
        db.Events.Add(studyNight);
        db.TicketTypes.Add(free);
        await db.SaveChangesAsync();

        _eventId = studyNight.EventId;
    }

    public Task DisposeAsync()
    {
        _testFactory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task RSVPs_sent_at_the_same_moment_book_one_ticket()
    {
        HttpClient client = await SignedInClientAsync();

        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, RacingRequests)
            .Select(_ => client.PostAsync($"/api/events/{_eventId}/rsvp", null)));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        using IServiceScope scope = _testFactory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.TicketRegistrations.CountAsync(registration => registration.EventId == _eventId));
        Assert.Equal(SeatsAlreadySold + 1, (await db.Events.AsNoTracking().SingleAsync(e => e.EventId == _eventId)).TicketsSold);
    }

    [Fact]
    public async Task Cancels_sent_at_the_same_moment_give_the_seat_back_once()
    {
        HttpClient client = await SignedInClientAsync();
        (await client.PostAsync($"/api/events/{_eventId}/rsvp", null)).EnsureSuccessStatusCode();

        HttpResponseMessage[] responses = await Task.WhenAll(Enumerable.Range(0, RacingRequests)
            .Select(_ => client.DeleteAsync($"/api/events/{_eventId}/rsvp")));

        Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.NoContent));
        Assert.Equal(RacingRequests - 1, responses.Count(response => response.StatusCode == HttpStatusCode.NotFound));
        using IServiceScope scope = _testFactory.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(SeatsAlreadySold, (await db.Events.AsNoTracking().SingleAsync(e => e.EventId == _eventId)).TicketsSold);
        Assert.Equal(RegistrationStatus.Canceled, (await db.TicketRegistrations.AsNoTracking().SingleAsync(registration => registration.EventId == _eventId)).Status);
    }

    /// <summary>Registers a non-member account and returns a client that sends its bearer token.</summary>
    private async Task<HttpClient> SignedInClientAsync()
    {
        HttpClient client = _testFactory.CreateClient();
        string email = $"rsvp-{Guid.NewGuid():N}@ccos.test";

        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/api/account/register",
            new RegisterAccountRequest("Test", "Racer", email, TestSecret));
        register.EnsureSuccessStatusCode();

        HttpResponseMessage login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = TestSecret });
        login.EnsureSuccessStatusCode();
        JsonElement body = await login.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }
}
