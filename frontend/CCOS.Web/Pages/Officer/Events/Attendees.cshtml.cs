using System.Text.Json;
using CCOS.Shared;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages.Officer.Events;

/// <summary>
/// The officer attendee page. The /Officer folder is protected by the Officer policy.
/// </summary>
public sealed class AttendeesModel(EventsApiClient eventsApi, ILogger<AttendeesModel> logger) : PageModel
{
    public EventAttendeesDto? Event { get; private set; }
    public bool Found => Event is not null;
    public bool LoadFailed { get; private set; }

    public async Task OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        try
        {
            Event = await eventsApi.GetAttendeesForOfficerAsync(id, cancellationToken);
            if (Event is null)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(ex, "Couldn't load attendees for event {EventId} from CCOS.Api.", id);
            LoadFailed = true;
        }
    }
}