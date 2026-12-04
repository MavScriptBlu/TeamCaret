using System.Net;
using System.Net.Http.Json;
using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Shared;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CCOS.Api.Tests;

/// <summary>Officer attendee data and access rules, exercised through the real API.</summary>
public sealed class OfficerEventAttendeesControllerTests :
    IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private readonly WebApplicationFactory<Program> _baseFactory;
    private WebApplicationFactory<Program> _factory = null!;
    private SqliteConnection _connection = null!;
    private HttpClient _officer = null!;
    private HttpClient _anonymous = null!;
    private HttpClient _nonOfficer = null!;
    private int _mainEventId;
    private int _otherEventId;
    private int _inactiveEventId;
    private int _emptyEventId;
    private int _canceledOrderEventId;

    public OfficerEventAttendeesControllerTests(WebApplicationFactory<Program> factory)
    {
        _baseFactory = factory;
    }

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();

        _factory = _baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Testing", "true");
            builder.ConfigureTestServices(services =>
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection)));
        });

        _officer = _factory.CreateClient();
        _anonymous = _factory.CreateClient();
        _nonOfficer = _factory.CreateClient();

        using (IServiceScope scope = _factory.Services.CreateScope())
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.EnsureCreatedAsync();
            await SeedAsync(db);
        }

        await TestAccounts.SignInAsOfficerAsync(_factory, _officer);
        await TestAccounts.SignInAsMemberAsync(_nonOfficer);
    }

    public async Task DisposeAsync()
    {
        _officer.Dispose();
        _anonymous.Dispose();
        _nonOfficer.Dispose();
        await _factory.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task Officer_attendee_list_groups_tickets_by_customer_type_and_status_and_count_matches_tickets()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_mainEventId));
        List<OfficerEventDto>? events = await _officer.GetFromJsonAsync<List<OfficerEventDto>>("/api/events/officer");

        Assert.NotNull(response);
        Assert.Equal(_mainEventId, response.EventId);
        Assert.Equal("Workshop", response.EventName);
        Assert.Equal(6, response.Attendees.Count);

        List<EventAttendeeDto> avaGeneral = response.Attendees
            .Where(attendee => attendee.Name == "Ava Stone" && attendee.TicketName == "General")
            .ToList();
        Assert.Equal(2, avaGeneral.Count);
        Assert.Contains(avaGeneral, attendee => attendee.OrderStatus == OrderStatuses.Paid && attendee.Quantity == 3);
        Assert.Contains(avaGeneral, attendee => attendee.OrderStatus == OrderStatuses.Pending && attendee.Quantity == 1);
        Assert.Contains(response.Attendees, attendee => attendee.Name == "Ava Stone"
            && attendee.TicketName == "VIP"
            && attendee.OrderStatus == OrderStatuses.Paid
            && attendee.Quantity == 1);
        Assert.Single(response.Attendees, attendee => attendee.Name == "Ben Lee"
            && attendee.TicketName == "General"
            && attendee.OrderStatus == OrderStatuses.Pending
            && attendee.Quantity == 1);
        Assert.Equal(2, response.Attendees.Count(attendee => attendee.Name == "Chris Kim"
            && attendee.TicketName == "General"
            && attendee.OrderStatus == OrderStatuses.Paid
            && attendee.Quantity == 1));

        Assert.NotNull(events);
        OfficerEventDto mainEvent = Assert.Single(events, item => item.Event.EventId == _mainEventId);
        Assert.Equal(8, response.Attendees.Sum(attendee => attendee.Quantity));
        Assert.Equal(response.Attendees.Sum(attendee => attendee.Quantity), mainEvent.GoingCount);
    }

    [Fact]
    public async Task Canceled_registrations_are_excluded_from_attendees_and_going_count()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_mainEventId));
        List<OfficerEventDto>? events = await _officer.GetFromJsonAsync<List<OfficerEventDto>>("/api/events/officer");

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Attendees, attendee => attendee.Name == "Canceled Person");
        Assert.NotNull(events);
        OfficerEventDto mainEvent = Assert.Single(events, item => item.Event.EventId == _mainEventId);
        Assert.Equal(8, mainEvent.GoingCount);
    }

    [Fact]
    public async Task Registrations_for_another_event_do_not_appear_in_this_event_list()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_mainEventId));
        EventAttendeesDto? otherEvent = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_otherEventId));

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Attendees, attendee => attendee.Name == "Other Event Person");
        Assert.NotNull(otherEvent);
        Assert.Contains(otherEvent.Attendees, attendee => attendee.Name == "Other Event Person");
    }

    [Fact]
    public async Task Inactive_event_attendees_remain_available_to_officers()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_inactiveEventId));

        Assert.NotNull(response);
        Assert.Equal("Inactive Workshop", response.EventName);
        Assert.Contains(response.Attendees, attendee => attendee.Name == "Inactive Person");
    }

    [Fact]
    public async Task Event_with_no_attendees_returns_an_empty_list_and_zero_count()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_emptyEventId));
        List<OfficerEventDto>? events = await _officer.GetFromJsonAsync<List<OfficerEventDto>>("/api/events/officer");

        Assert.NotNull(response);
        Assert.Empty(response.Attendees);
        Assert.NotNull(events);
        OfficerEventDto emptyEvent = Assert.Single(events, item => item.Event.EventId == _emptyEventId);
        Assert.Equal(0, emptyEvent.GoingCount);
    }

    [Fact]
    public async Task Purchased_registration_on_a_canceled_order_is_not_counted_as_going()
    {
        EventAttendeesDto? response = await _officer.GetFromJsonAsync<EventAttendeesDto>(AttendeesPath(_canceledOrderEventId));
        List<OfficerEventDto>? events = await _officer.GetFromJsonAsync<List<OfficerEventDto>>("/api/events/officer");

        Assert.NotNull(response);
        Assert.DoesNotContain(response.Attendees, attendee => attendee.Name == "Stale Order Person");
        Assert.NotNull(events);
        OfficerEventDto canceledOrderEvent = Assert.Single(events, item => item.Event.EventId == _canceledOrderEventId);
        Assert.Equal(0, canceledOrderEvent.GoingCount);
    }

    [Fact]
    public async Task Attendee_endpoint_returns_404_for_an_unknown_event()
    {
        HttpResponseMessage response = await _officer.GetAsync(AttendeesPath(99999));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Attendee_endpoint_requires_an_officer()
    {
        HttpResponseMessage anonymous = await _anonymous.GetAsync(AttendeesPath(_mainEventId));
        HttpResponseMessage nonOfficer = await _nonOfficer.GetAsync(AttendeesPath(_mainEventId));

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, nonOfficer.StatusCode);
    }

    [Fact]
    public async Task Public_event_endpoints_do_not_expose_attendee_names_or_lists()
    {
        string publicList = await _anonymous.GetStringAsync("/api/events");
        string publicEvent = await _anonymous.GetStringAsync($"/api/events/{_mainEventId}");

        Assert.DoesNotContain("Ava Stone", publicList);
        Assert.DoesNotContain("Ava Stone", publicEvent);
        Assert.DoesNotContain("attendees", publicList, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("attendees", publicEvent, StringComparison.OrdinalIgnoreCase);
    }

    private async Task SeedAsync(AppDbContext db)
    {
        Venue venue = new() { Name = "Attendee Venue", Capacity = 100 };
        Event mainEvent = NewEvent(venue, "Workshop", active: true, sold: 8);
        Event otherEvent = NewEvent(venue, "Other Workshop", active: true, sold: 1);
        Event inactiveEvent = NewEvent(venue, "Inactive Workshop", active: false, sold: 1);
        Event emptyEvent = NewEvent(venue, "Empty Workshop", active: true, sold: 0);
        Event canceledOrderEvent = NewEvent(venue, "Canceled Order Workshop", active: true, sold: 0);
        TicketType mainTicket = NewTicket(mainEvent, "General");
        TicketType secondMainTicket = NewTicket(mainEvent, "VIP");
        TicketType otherTicket = NewTicket(otherEvent, "Other ticket");
        TicketType inactiveTicket = NewTicket(inactiveEvent, "General");
        TicketType emptyTicket = NewTicket(emptyEvent, "General");
        TicketType canceledOrderTicket = NewTicket(canceledOrderEvent, "General");

        db.Events.AddRange(mainEvent, otherEvent, inactiveEvent, emptyEvent, canceledOrderEvent);
        db.TicketTypes.AddRange(mainTicket, secondMainTicket, otherTicket, inactiveTicket, emptyTicket, canceledOrderTicket);
        await db.SaveChangesAsync();

        _mainEventId = mainEvent.EventId;
        _otherEventId = otherEvent.EventId;
        _inactiveEventId = inactiveEvent.EventId;
        _emptyEventId = emptyEvent.EventId;
        _canceledOrderEventId = canceledOrderEvent.EventId;

        Customer ava = new() { FirstName = "Ava", LastName = "Stone" };
        await AddOrderAsync(db, _mainEventId, mainTicket, ava, OrderStatuses.Paid, RegistrationStatus.Purchased, 3);
        await AddOrderAsync(db, _mainEventId, mainTicket, ava, OrderStatuses.Pending, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _mainEventId, secondMainTicket, ava, OrderStatuses.Paid, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _mainEventId, mainTicket, new Customer { FirstName = "Ben", LastName = "Lee" }, OrderStatuses.Pending, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _mainEventId, mainTicket, new Customer { FirstName = "Chris", LastName = "Kim" }, OrderStatuses.Paid, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _mainEventId, mainTicket, new Customer { FirstName = "Chris", LastName = "Kim" }, OrderStatuses.Paid, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _mainEventId, mainTicket, new Customer { FirstName = "Canceled", LastName = "Person" }, OrderStatuses.Canceled, RegistrationStatus.Canceled, 1);
        await AddOrderAsync(db, _otherEventId, otherTicket, new Customer { FirstName = "Other Event", LastName = "Person" }, OrderStatuses.Paid, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _inactiveEventId, inactiveTicket, new Customer { FirstName = "Inactive", LastName = "Person" }, OrderStatuses.Paid, RegistrationStatus.Purchased, 1);
        await AddOrderAsync(db, _canceledOrderEventId, canceledOrderTicket, new Customer { FirstName = "Stale Order", LastName = "Person" }, OrderStatuses.Canceled, RegistrationStatus.Purchased, 1);
    }

    private static async Task AddOrderAsync(
        AppDbContext db,
        int eventId,
        TicketType ticket,
        Customer customer,
        string orderStatus,
        RegistrationStatus registrationStatus,
        int quantity)
    {
        Order order = new()
        {
            Customer = customer,
            OrderDate = DateTime.UtcNow,
            Status = orderStatus,
            TotalAmount = ticket.Price * quantity,
        };
        OrderLine line = new()
        {
            Order = order,
            ProductId = ticket.ProductId,
            Quantity = quantity,
            UnitPrice = ticket.Price,
            ProductNameSnapshot = ticket.Name,
        };
        order.OrderLines.Add(line);

        for (int ticketNumber = 0; ticketNumber < quantity; ticketNumber++)
        {
            line.TicketRegistrations.Add(new TicketRegistration
            {
                EventId = eventId,
                TicketTypeId = ticket.ProductId,
                OrderLine = line,
                Status = registrationStatus,
                CreatedAtUtc = DateTime.UtcNow,
                CanceledAtUtc = registrationStatus == RegistrationStatus.Canceled ? DateTime.UtcNow : null,
            });
        }

        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }

    private static Event NewEvent(Venue venue, string name, bool active, int sold) => new()
    {
        Venue = venue,
        Name = name,
        StartsAtUtc = DateTime.UtcNow.AddDays(10),
        EndsAtUtc = DateTime.UtcNow.AddDays(10).AddHours(2),
        TicketCapacity = 20,
        TicketsSold = sold,
        IsActive = active,
    };

    private static TicketType NewTicket(Event @event, string name) => new()
    {
        Event = @event,
        Category = "Tickets",
        Name = name,
        Price = 10m,
        MemberPrice = 10m,
        StockQuantity = 0,
    };

    private static string AttendeesPath(int eventId) => $"/api/events/officer/{eventId}/attendees";
}