using CCOS.Api;
using CCOS.Api.Authorization;
using CCOS.Api.Health;
using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Repositories;
using CCOS.Shared;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Tests set this flag so Program.cs doesn't register its own DbContext (tests bring their own).
bool isTestMode = builder.Configuration.GetValue<bool>("Testing");

// ---- Services (things the app can use) ----
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Finds the controller classes (like ProductsController) and turns them into endpoints.
builder.Services.AddControllers();

// ─────────────────────────────────────────────────────────────────────────────
// Database Configuration
// ─────────────────────────────────────────────────────────────────────────────
// Production/Staging: PostgreSQL via ConnectionStrings:CCOS (required).
// Development: PostgreSQL when ConnectionStrings:CCOS is set (recommended),
//              otherwise falls back to a local SQLite file (ccos-dev.db) so
//              the API can run without Docker or a database server.
//
// To use PostgreSQL in Development:
//   1. Start the database: docker compose up -d ccos-db (or: task db)
//   2. Set the connection string in user secrets (see backend/README.md step 3)
//   3. Run migrations: task migrate
//
// The SQLite fallback is intentional for quick local runs without Docker,
// but PostgreSQL is the only supported database for tests and production.
// See backend/README.md "No database? No problem" for details.
// ─────────────────────────────────────────────────────────────────────────────
string? connectionString = builder.Configuration.GetConnectionString("CCOS");
bool useLocalDatabase = string.IsNullOrWhiteSpace(connectionString);

if (!isTestMode && useLocalDatabase && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "ConnectionStrings:CCOS must be set outside Development. " +
        "See backend/README.md for setup instructions.");
}

if (!isTestMode)
{
    // Hands out a database connection (AppDbContext) to anything that asks for one.
    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        // SQLite fallback for Development only when no connection string is configured.
        // This file is gitignored and auto-created with seed data on first run.
        if (useLocalDatabase)
        {
            string databasePath = Path.Combine(builder.Environment.ContentRootPath, "ccos-dev.db");
            options.UseSqlite($"Data Source={databasePath}");
        }
        else
        {
            // PostgreSQL: the production database.
            // Use this in Development too for consistency with prod.
            options.UseNpgsql(connectionString);
        }
    });
}

// GET /health (CAR-84): "Healthy" when the database can be reached, "Unhealthy" (503) when it can't.
// Hosts use it to check the API is up. No sign-in needed, and it shows nothing private.
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

// One repository per web request, so it shares that request's database connection.
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<ProductImageRepository>();
builder.Services.AddScoped<EventRepository>();
builder.Services.AddScoped<EventAttendeeRepository>();
builder.Services.AddScoped<VenueRepository>();
builder.Services.AddScoped<MemberRepository>();
builder.Services.AddScoped<AccountRepository>();

// Placing an order (CAR-91) holds seats through TicketBookingRepository in the same request and transaction.
builder.Services.AddScoped<TicketBookingRepository>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<RsvpRepository>();

// The club's "today" (America/Chicago) for every membership check (CAR-28).
builder.Services.AddSingleton<ClubClock>();

// ---- Sign-in (CAR-67, docs/CAR-52_Login_Approach.md) ----
// ASP.NET Core Identity with its accounts in our database. AddIdentityApiEndpoints turns on
// bearer tokens: the website signs in through /api/auth/login, keeps the token on the server,
// and sends it on every API call.
builder.Services.AddIdentityApiEndpoints<AppUser>(options =>
    {
        // One account per email address.
        options.User.RequireUniqueEmail = true;
    })
    // Roles, for the Advisor (ClubRoles). Members and officers come from their own tables, not roles.
    .AddRoles<IdentityRole>()
    // CAR-122: put the person's name in their sign-in, so saves can record who did it.
    .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
    .AddEntityFrameworkStores<AppDbContext>();

// CAR-122: tells AppDbContext who is making the change when something is removed or an order's
// status changes.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActorName, HttpActorName>();

// CAR-83: the API only accepts bearer tokens, never a sign-in cookie. AddIdentityApiEndpoints
// would otherwise also accept Identity's cookie, and a browser sends cookies along on requests
// that another site starts (cross-site request forgery). A bearer token has to be added on
// purpose, so another site can't borrow it. The website already calls the API server-to-server
// with the token (ApiBearerTokenHandler), and its own forms keep their anti-forgery tokens.
// A login with ?useCookies=true still answers, but the cookie it hands out opens nothing here.
builder.Services.Configure<AuthenticationOptions>(options =>
{
    options.DefaultScheme = IdentityConstants.BearerScheme;
    options.DefaultAuthenticateScheme = IdentityConstants.BearerScheme;
    options.DefaultChallengeScheme = IdentityConstants.BearerScheme;
    options.DefaultForbidScheme = IdentityConstants.BearerScheme;
});

// This is an API: answer 401 (not signed in) and 403 (not allowed) instead of redirecting to a login page.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// The two access rules. Both check the Members and Officers tables (and the Advisor role for Officer)
// on every request, so nothing about membership is cached in the token.
builder.Services.AddScoped<IAuthorizationHandler, MembershipAuthorizationHandler>();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(ClubPolicies.Member, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new MembershipRequirement(officerRequired: false)))
    .AddPolicy(ClubPolicies.Officer, policy => policy
        .RequireAuthenticatedUser()
        .AddRequirements(new MembershipRequirement(officerRequired: true)));

WebApplication app = builder.Build();

// ---- Startup work ----
// Development: create the tables if needed and add sample products (SQLite or PostgreSQL).
// Skip in test mode - tests manage their own database state.
if (app.Environment.IsDevelopment() && !isTestMode)
{
    await DevelopmentData.EnsureCreatedAndSeededAsync(app.Services, useLocalDatabase, app.Lifetime.ApplicationStopping);
}

// Outside Development nothing creates or updates the tables on its own. Run the migrations from a
// computer that can reach the database, or set Database:MigrateOnStartup to true (environment
// variable Database__MigrateOnStartup) so the API applies them each time it starts.
// No sample data or sample logins are added outside Development, unless the switch below is on.
// See docs/DEPLOYMENT.md (CAR-84).
// Environment variable: Database__SeedSampleData.
const string SampleDataSettingKey = "Database:SeedSampleData";
bool seedSampleData = app.Configuration.GetValue<bool>(SampleDataSettingKey);

if (!app.Environment.IsDevelopment() && !isTestMode && seedSampleData)
{
    // The hosted demo site (Azure) starts with an empty database, so the store has nothing in it
    // and nobody can sign in. Database:SeedSampleData = true (environment variable
    // Database__SeedSampleData) adds the same sample products, venues, events and logins we get
    // locally. It also applies the migrations first, and it only adds what's missing, so it's safe
    // to leave on. The logins only show up when SampleAccounts:Password is set too.
    // Heads up: those sample logins work on the public site, so take them out before a real launch.
    await DevelopmentData.EnsureCreatedAndSeededAsync(app.Services, useLocalDatabase: false, app.Lifetime.ApplicationStopping);
}
else if (!app.Environment.IsDevelopment() && !isTestMode && app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using IServiceScope scope = app.Services.CreateScope();
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync(app.Lifetime.ApplicationStopping);
}

// ---- Request pipeline (what happens to each incoming request, in order) ----
if (app.Environment.IsDevelopment())
{
    // Publishes the API description (OpenAPI) so tools can read what endpoints exist.
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Read the sign-in token on each request, then apply the access rules.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

// Identity's built-in endpoints under /api/auth: login, refresh, forgot and reset password, and so on.
// Its /register is turned off because it would create a login without a Customer (every login needs one);
// accounts are created through POST /api/account/register instead (AccountController).
RouteGroupBuilder identityApi = app.MapGroup("/api/auth");
identityApi.AddEndpointFilter(async (context, next) =>
{
    if (context.HttpContext.Request.Path.Value?.EndsWith("/register", StringComparison.OrdinalIgnoreCase) == true)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            detail: "Create accounts with POST /api/account/register.");
    }

    return await next(context);
});
identityApi.MapIdentityApi<AppUser>();
app.Run();
