using System.Net;
using CCOS.Shared;
using CCOS.Web.Pages.Officer.Events;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Contrib.HttpClient;

namespace CCOS.Web.Tests.Pages.Officer.Events;

public sealed class AttendeesModelTests
{
    private readonly Mock<HttpMessageHandler> _handlerMock = new();
    private readonly AttendeesModel _model;

    public AttendeesModelTests()
    {
        HttpClient client = _handlerMock.CreateClient();
        client.BaseAddress = new Uri("http://localhost");
        _model = new AttendeesModel(new EventsApiClient(client), new Mock<ILogger<AttendeesModel>>().Object)
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() },
        };
    }

    [Fact]
    public async Task OnGet_loads_event_and_attendee_details_from_the_officer_endpoint()
    {
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/events/officer/7/attendees")
            .ReturnsJsonResponse(new EventAttendeesDto(
                7,
                "Robot Night",
                [new EventAttendeeDto("Ava Stone", "General", OrderStatuses.Paid, 3)]));

        await _model.OnGetAsync(7, CancellationToken.None);

        Assert.True(_model.Found);
        Assert.False(_model.LoadFailed);
        EventAttendeesDto loadedEvent = Assert.IsType<EventAttendeesDto>(_model.Event);
        Assert.Equal("Robot Night", loadedEvent.EventName);
        EventAttendeeDto attendee = Assert.Single(loadedEvent.Attendees);
        Assert.Equal("Ava Stone", attendee.Name);
        Assert.Equal("General", attendee.TicketName);
        Assert.Equal(OrderStatuses.Paid, attendee.OrderStatus);
        Assert.Equal(3, attendee.Quantity);
        _handlerMock.VerifyRequest(HttpMethod.Get, "http://localhost/api/events/officer/7/attendees", Times.Once());
    }

    [Fact]
    public async Task OnGet_preserves_an_empty_attendee_list_for_the_empty_state()
    {
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/events/officer/7/attendees")
            .ReturnsJsonResponse(new EventAttendeesDto(7, "Robot Night", []));

        await _model.OnGetAsync(7, CancellationToken.None);

        Assert.True(_model.Found);
        EventAttendeesDto loadedEvent = Assert.IsType<EventAttendeesDto>(_model.Event);
        Assert.Empty(loadedEvent.Attendees);
    }

    [Fact]
    public async Task OnGet_sets_404_when_the_API_does_not_find_the_event()
    {
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/events/officer/7/attendees")
            .ReturnsResponse(HttpStatusCode.NotFound);

        await _model.OnGetAsync(7, CancellationToken.None);

        Assert.False(_model.Found);
        Assert.Equal(StatusCodes.Status404NotFound, _model.Response.StatusCode);
    }

    [Fact]
    public async Task OnGet_shows_a_friendly_failure_state_when_the_API_is_unavailable()
    {
        _handlerMock.SetupRequest(HttpMethod.Get, "http://localhost/api/events/officer/7/attendees")
            .Throws(new HttpRequestException("down"));

        await _model.OnGetAsync(7, CancellationToken.None);

        Assert.True(_model.LoadFailed);
        Assert.False(_model.Found);
    }
}