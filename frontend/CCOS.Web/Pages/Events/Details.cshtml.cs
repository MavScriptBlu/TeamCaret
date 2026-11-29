using System.Net;
using System.Text.Json;
using CCOS.Shared;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages.Events;

/// <summary>
/// Event page (/Events/Details/{id}): image, name, date and time, venue, categories,
/// ticket price, RSVP and description. Loads the event from CCOS.Api (CAR-50). The officer
/// menu can remove the event (CAR-56): it is only hidden (soft-deleted) and can be restored.
/// </summary>
public class DetailsModel(EventsApiClient eventsApi, ILogger<DetailsModel> logger) : PageModel
{
    private static readonly Action<ILogger, int, Exception?> EventRemoveTimeoutLog =
        LoggerMessage.Define<int>(LogLevel.Error, new EventId(1, nameof(EventRemoveTimeoutLog)),
            "The event API request timed out while removing event {EventId}");

    private static readonly Action<ILogger, int, Exception?> EventRemoveUnreachableLog =
        LoggerMessage.Define<int>(LogLevel.Error, new EventId(2, nameof(EventRemoveUnreachableLog)),
            "The event API could not be reached while removing event {EventId}");

    private static readonly Action<ILogger, int?, Exception?> EventLoadFailedLog =
        LoggerMessage.Define<int?>(LogLevel.Error, new EventId(3, nameof(EventLoadFailedLog)),
            "Couldn't load event {EventId} from CCOS.Api.");

    private static readonly Action<ILogger, int, HttpStatusCode, Exception?> EventRemoveFailedLog =
        LoggerMessage.Define<int, HttpStatusCode>(LogLevel.Error, new EventId(4, nameof(EventRemoveFailedLog)),
            "Failed to remove event {EventId}. Status code: {StatusCode}");

    /// <summary>
    /// The event to show, or null when no active event matches the id.
    /// </summary>
    public EventInfo? Event { get; private set; }

    /// <summary>
    /// Regular ticket price, for example "$10.00", "from $5.00" or "Free".
    /// Null for members-only events and when no tickets are on sale.
    /// </summary>
    public string? PriceText { get; private set; }

    /// <summary>
    /// Member ticket price. Shown when it differs from the regular price,
    /// and always for members-only events. Null when no tickets are on sale.
    /// </summary>
    public string? MemberPriceText { get; private set; }

    /// <summary>
    /// True when there is a member price the visitor can't see (not a current member, CAR-69).
    /// The page shows "log in as a member to see it" instead.
    /// </summary>
    public bool MemberPriceHidden { get; private set; }

    /// <summary>
    /// True when the API couldn't be reached, so the page shows an error message instead.
    /// </summary>
    public bool LoadFailed { get; private set; }

    /// <summary>The ticket types the visitor can add to the cart (CAR-92). Empty when they can't buy tickets.</summary>
    public IReadOnlyList<TicketOption> TicketOptions { get; private set; } = [];

    /// <summary>How many tickets for this event are already in the cart.</summary>
    public int TicketsInCart { get; private set; }

    /// <summary>The most tickets the visitor can still add (the seats left, less what's in their cart).</summary>
    public int MaxMoreTickets { get; private set; }

    /// <summary>
    /// Why tickets can't be added to the cart, for example "This event has ended.", or null when they can.
    /// </summary>
    public string? NoTicketsReason { get; private set; }

    /// <summary>True when the page shows the ticket Add to cart form.</summary>
    public bool CanAddTickets => NoTicketsReason is null && TicketOptions.Count > 0;

    /// <summary>TempData key for RSVP messages ("You're going!", "Your RSVP is canceled").</summary>
    public static string RsvpMessageKey => "RsvpMessage";

    /// <summary>What the RSVP area shows (CAR-94).</summary>
    public RsvpView Rsvp { get; private set; } = RsvpView.Hidden;

    /// <summary>How many tickets the signed-in person holds for this event.</summary>
    public int RsvpTickets { get; private set; }

    /// <summary>True when the person's ticket is a free RSVP, so Cancel RSVP can give it back.</summary>
    public bool CanCancelRsvp { get; private set; }

    /// <summary>
    /// Loads the event and works out the price text to show. Sends a 404 when the id is
    /// missing or no active event matches, and shows an error message when the API fails.
    /// </summary>
    /// <param name="id">The event id from the URL.</param>
    public async Task OnGetAsync(int? id, [FromServices] RsvpApiClient rsvpApi, CancellationToken cancellationToken)
    {
        try
        {
            var dto = id is int eventId ? await eventsApi.GetAsync(eventId, cancellationToken) : null;
            Event = dto is null ? null : EventMapping.ToEventInfo(dto);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            EventLoadFailedLog(logger, id, ex);
            LoadFailed = true;
            return;
        }

        // Unknown or canceled event: send a 404. The page shows its "not found" message.
        if (Event is null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        // Same rule as the event cards on /Events (CAR-76): members-only events show just the
        // member price; other events show the regular price, plus the member price when it's different.
        var prices = TicketPrices.ForEvent(Event);
        PriceText = prices.Regular;
        MemberPriceText = prices.Member;
        MemberPriceHidden = TicketPrices.MemberPriceHidden(Event);

        SetUpAddToCart(Event);
        await SetUpRsvpAsync(Event, rsvpApi, cancellationToken);
    }

    // Ticket Add to cart (CAR-92): how many more fit, and the ticket type choices.
    private void SetUpAddToCart(EventInfo eventInfo)
    {
        var cart = HttpContext.GetCart();
        TicketsInCart = cart.TicketsFor(eventInfo.EventId);
        // Never more than the order API takes of one item at a time (CAR-103).
        MaxMoreTickets = Cart.LimitPerLine(Math.Max(0, eventInfo.SeatsLeft - TicketsInCart));
        NoTicketsReason = WhyNoTickets(eventInfo, User.IsCurrentMember(), DateTime.UtcNow)
            ?? (MaxMoreTickets == 0 ? "Your cart already has all the seats left for this event." : null);
        if (NoTicketsReason is null)
        {
            TicketOptions = eventInfo.TicketTypes
                .Where(ticketType => ticketType.IsActive)
                .Select(ticketType => new TicketOption(
                    ticketType.TicketTypeId,
                    $"{ticketType.Name} · {TicketPrices.Format(Cart.PriceYouPay(ticketType.Price, ticketType.MemberPrice))}"))
                .ToList();
        }

    }

    // RSVP (CAR-94): whether the signed-in person is going, and what the RSVP area shows.
    private async Task SetUpRsvpAsync(EventInfo eventInfo, RsvpApiClient rsvpApi, CancellationToken cancellationToken)
    {
        var isSignedIn = User.Identity?.IsAuthenticated == true;
        var status = isSignedIn ? await RsvpStatusAsync(eventInfo.EventId, rsvpApi, cancellationToken) : null;

        RsvpTickets = status?.Tickets ?? 0;
        CanCancelRsvp = status?.CanCancel == true;
        Rsvp = RsvpViewFor(eventInfo, isSignedIn, User.IsCurrentMember(), status?.Going == true, DateTime.UtcNow);
    }

    // The RSVP status, or null when the API can't be reached (the RSVP button still works; the
    // page just can't say "You're going" right now).
    private async Task<RsvpStatusDto?> RsvpStatusAsync(int eventId, RsvpApiClient rsvpApi, CancellationToken cancellationToken)
    {
        try
        {
            return await rsvpApi.GetStatusAsync(eventId, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            EventLoadFailedLog(logger, eventId, ex);
            return null;
        }
    }

    /// <summary>
    /// The RSVP button (CAR-94). Signing in is required. A free event (price $0 for this visitor)
    /// reserves one ticket right away through the API; a paid event adds one ticket to the cart
    /// instead and goes to the cart, where checkout finishes it.
    /// </summary>
    /// <param name="id">The event id from the URL.</param>
    /// <param name="rsvpApi">Calls the RSVP endpoints.</param>
    /// <param name="cancellationToken">Stops the work when the visitor leaves.</param>
    public async Task<IActionResult> OnPostRsvpAsync(int? id, [FromServices] RsvpApiClient rsvpApi, CancellationToken cancellationToken)
    {
        if (id is not int eventId)
        {
            return RedirectToPage("/Events/Index");
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            return LogInAndComeBack(eventId);
        }

        var (eventInfo, loadFailed) = await LoadEventForRsvpAsync(eventId, cancellationToken);
        if (loadFailed)
        {
            TempData[CartMessages.ErrorKey] = RsvpTryAgainLater;
            return RedirectToPage("/Events/Details", new { id = eventId });
        }

        if (eventInfo is null || !eventInfo.IsActive)
        {
            TempData["EventError"] = "That event could not be found. It may have been removed.";
            return RedirectToPage("/Events/Index");
        }

        // A paid event: one ticket of the cheapest type goes in the cart, then on to the cart.
        var cheapest = CheapestTicket(eventInfo);
        if (cheapest is not null && Cart.PriceYouPay(cheapest.Price, cheapest.MemberPrice) > 0m)
        {
            return await AddRsvpTicketToCartAsync(eventInfo, cheapest, cancellationToken);
        }

        var response = await SendRsvpAsync(() => rsvpApi.RsvpAsync(eventId, cancellationToken), eventId, cancellationToken);
        return AnswerRsvp(response, eventInfo);
    }

    // What the visitor sees after a free RSVP: login, "You're going", or why it didn't work.
    private IActionResult AnswerRsvp(RsvpResponse? response, EventInfo eventInfo)
    {
        if (response?.StatusCode == HttpStatusCode.Unauthorized)
        {
            return LogInAndComeBack(eventInfo.EventId);
        }

        if (response?.StatusCode == HttpStatusCode.OK)
        {
            TempData[RsvpMessageKey] = $"You're going to {eventInfo.Name}! It's in My orders too.";
        }
        else
        {
            TempData[CartMessages.ErrorKey] = response?.Message ?? RsvpTryAgainLater;
        }

        return RedirectToPage("/Events/Details", new { id = eventInfo.EventId });
    }

    // The event for an RSVP, and whether the API couldn't be reached.
    private async Task<(EventInfo? Event, bool Failed)> LoadEventForRsvpAsync(int eventId, CancellationToken cancellationToken)
    {
        try
        {
            var dto = await eventsApi.GetAsync(eventId, cancellationToken);
            return (dto is null ? null : EventMapping.ToEventInfo(dto), false);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            EventLoadFailedLog(logger, eventId, ex);
            return (null, true);
        }
    }

    // RSVP to a paid event: one ticket in the cart (with the usual Add to cart checks), then the cart.
    private async Task<IActionResult> AddRsvpTicketToCartAsync(EventInfo eventInfo, TicketTypeInfo ticketType, CancellationToken cancellationToken)
    {
        var added = await OnPostAddToCartAsync(eventInfo.EventId, ticketType.TicketTypeId, 1, cancellationToken);
        if (TempData.Peek(CartMessages.MessageKey) is not string)
        {
            return added;
        }

        TempData[CartMessages.MessageKey] = $"Added a {eventInfo.Name} ticket to your cart. Check out to finish your RSVP.";
        return RedirectToPage("/Cart");
    }

    // Calls an RSVP endpoint. Null when the API can't be reached.
    private async Task<RsvpResponse?> SendRsvpAsync(Func<Task<RsvpResponse>> call, int eventId, CancellationToken cancellationToken)
    {
        try
        {
            return await call();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            EventLoadFailedLog(logger, eventId, ex);
            return null;
        }
    }

    // Log in, then come back to this event.
    private RedirectToPageResult LogInAndComeBack(int eventId) =>
        RedirectToPage("/Account/Login", new { returnUrl = $"/Events/Details/{eventId}", loginFirst = true });

    /// <summary>The Cancel RSVP button (CAR-94): gives the seat back.</summary>
    /// <param name="id">The event id from the URL.</param>
    /// <param name="rsvpApi">Calls the RSVP endpoints.</param>
    /// <param name="cancellationToken">Stops the work when the visitor leaves.</param>
    public async Task<IActionResult> OnPostCancelRsvpAsync(int? id, [FromServices] RsvpApiClient rsvpApi, CancellationToken cancellationToken)
    {
        if (id is not int eventId)
        {
            return RedirectToPage("/Events/Index");
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            return LogInAndComeBack(eventId);
        }

        var response = await SendRsvpAsync(() => rsvpApi.CancelAsync(eventId, cancellationToken), eventId, cancellationToken);
        if (response?.StatusCode == HttpStatusCode.NoContent)
        {
            TempData[RsvpMessageKey] = "Your RSVP is canceled and your seat was given back.";
        }
        else
        {
            TempData[CartMessages.ErrorKey] = response?.Message ?? RsvpTryAgainLater;
        }

        return RedirectToPage("/Events/Details", new { id = eventId });
    }

    /// <summary>
    /// What the RSVP area shows, in order: nothing when tickets aren't on sale or sales have
    /// closed; Sold out; Going; Log in to RSVP; Members only; then RSVP (free) or RSVP and pay at
    /// checkout (paid).
    /// </summary>
    /// <param name="eventInfo">The event.</param>
    /// <param name="isSignedIn">True when someone is signed in.</param>
    /// <param name="isCurrentMember">True for a current member.</param>
    /// <param name="isGoing">True when the signed-in person already holds a ticket.</param>
    /// <param name="nowUtc">The time now, in UTC.</param>
    public static RsvpView RsvpViewFor(EventInfo eventInfo, bool isSignedIn, bool isCurrentMember, bool isGoing, DateTime nowUtc)
    {
        var cheapest = CheapestTicket(eventInfo);
        if (cheapest is null || eventInfo.StartsAtUtc <= nowUtc)
        {
            return RsvpView.Hidden;
        }

        if (isGoing)
        {
            return RsvpView.Going;
        }

        if (eventInfo.SeatsLeft <= 0)
        {
            return RsvpView.SoldOut;
        }

        if (!isSignedIn)
        {
            return RsvpView.SignIn;
        }

        if (eventInfo.MembersOnly && !isCurrentMember)
        {
            return RsvpView.MembersOnly;
        }

        return Cart.PriceYouPay(cheapest.Price, cheapest.MemberPrice) == 0m ? RsvpView.Free : RsvpView.Paid;
    }

    // The active ticket type that costs this visitor the least, or null when none are on sale.
    private static TicketTypeInfo? CheapestTicket(EventInfo eventInfo) => eventInfo.TicketTypes
        .Where(ticketType => ticketType.IsActive)
        .OrderBy(ticketType => Cart.PriceYouPay(ticketType.Price, ticketType.MemberPrice))
        .FirstOrDefault();

    private const string RsvpTryAgainLater = "We couldn't update your RSVP right now. Please try again in a few minutes.";

    /// <summary>
    /// The Add to cart button for tickets (CAR-92). Loads the event again, so the rules are checked
    /// with fresh data: tickets on sale, the event hasn't started, members-only events need a current
    /// member, and the cart never holds more tickets than the event has seats. Then comes back to
    /// the event page with a message.
    /// </summary>
    /// <param name="id">The event id from the URL.</param>
    /// <param name="ticketTypeId">The ticket type picked (the only one when there's just one).</param>
    /// <param name="quantity">How many tickets, from the Qty box.</param>
    public async Task<IActionResult> OnPostAddToCartAsync(int? id, int ticketTypeId, int quantity, CancellationToken cancellationToken)
    {
        if (id is not int eventId)
        {
            return RedirectToPage("/Events/Index");
        }

        EventInfo? eventInfo;
        try
        {
            var dto = await eventsApi.GetAsync(eventId, cancellationToken);
            eventInfo = dto is null ? null : EventMapping.ToEventInfo(dto);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            EventLoadFailedLog(logger, eventId, ex);
            TempData[CartMessages.ErrorKey] = CartMessages.TryAgainLater;
            return RedirectToPage("/Events/Details", new { id = eventId });
        }

        if (eventInfo is null || !eventInfo.IsActive)
        {
            TempData["EventError"] = "That event could not be found. It may have been removed.";
            return RedirectToPage("/Events/Index");
        }

        var backToEvent = RedirectToPage("/Events/Details", new { id = eventId });

        var reason = WhyNoTickets(eventInfo, User.IsCurrentMember(), DateTime.UtcNow);
        if (reason is not null)
        {
            TempData[CartMessages.ErrorKey] = reason;
            return backToEvent;
        }

        var ticketType = eventInfo.TicketTypes.FirstOrDefault(type => type.IsActive && type.TicketTypeId == ticketTypeId);
        if (ticketType is null)
        {
            TempData[CartMessages.ErrorKey] = "Choose a ticket type.";
            return backToEvent;
        }

        if (quantity < 1)
        {
            TempData[CartMessages.ErrorKey] = CartMessages.PickAQuantity;
            return backToEvent;
        }

        var cart = HttpContext.GetCart();
        // Seats left counts tickets already reserved (CAR-102), so a sold out event can't go in the cart.
        var max = Cart.LimitPerLine(cart.MaxTickets(eventId, ticketTypeId, eventInfo.SeatsLeft));
        if (max == 0 && cart.TicketsFor(eventId) > 0)
        {
            TempData[CartMessages.ErrorKey] = "Your cart already has all the seats left for this event.";
            return backToEvent;
        }

        var result = cart.Add(CartItemKind.Ticket, ticketTypeId, eventId, quantity, max);
        if (result != CartAddResult.NoneAvailable)
        {
            HttpContext.SaveCart(cart);
        }

        CartMessages.Put(TempData, result, $"{eventInfo.Name} – {ticketType.Name} ticket", quantity,
            cart.QuantityOf(CartItemKind.Ticket, ticketTypeId), max);
        return backToEvent;
    }

    /// <summary>
    /// Why tickets for this event can't go in the cart, or null when they can (CAR-92). Shared by
    /// the event page and the Cart page.
    /// </summary>
    /// <param name="eventInfo">The event.</param>
    /// <param name="isCurrentMember">True when the visitor is a current member.</param>
    /// <param name="nowUtc">The time now, in UTC.</param>
    public static string? WhyNoTickets(EventInfo eventInfo, bool isCurrentMember, DateTime nowUtc)
    {
        if (!eventInfo.TicketTypes.Any(ticketType => ticketType.IsActive))
        {
            return "Tickets aren't on sale yet.";
        }

        // Same cutoff as POST /api/orders (CAR-91): tickets stop selling once the event starts.
        if (eventInfo.StartsAtUtc <= nowUtc)
        {
            return "Ticket sales have closed for this event.";
        }

        if (eventInfo.MembersOnly && !isCurrentMember)
        {
            return "Members only: log in as a current member to get tickets.";
        }

        if (eventInfo.SeatsLeft <= 0)
        {
            return "Sold out.";
        }

        return null;
    }

    /// <summary>
    /// One choice in the ticket type dropdown, for example "General · $5.00".
    /// </summary>
    /// <param name="TicketTypeId">The ticket type id the form sends.</param>
    /// <param name="Label">The ticket name and the price this visitor pays.</param>
    public sealed record TicketOption(int TicketTypeId, string Label);

    /// <summary>What the RSVP area on the event page shows (CAR-94).</summary>
    public enum RsvpView
    {
        /// <summary>No RSVP area: tickets aren't on sale, or sales have closed.</summary>
        Hidden,

        /// <summary>A "Log in to RSVP" link.</summary>
        SignIn,

        /// <summary>A free event: RSVP reserves a ticket right away.</summary>
        Free,

        /// <summary>A paid event: RSVP adds a ticket to the cart.</summary>
        Paid,

        /// <summary>Members only, and the visitor isn't a current member.</summary>
        MembersOnly,

        /// <summary>Every seat is taken.</summary>
        SoldOut,

        /// <summary>The visitor already holds a ticket.</summary>
        Going,
    }

    /// <summary>
    /// The Remove event button (after the officer says yes in the dialog). Soft-removes the event
    /// through DELETE /api/events/{id}, then goes to the Events page. The row stays in the database.
    /// </summary>
    /// <param name="id">The event id from the URL.</param>
    public async Task<IActionResult> OnPostRemoveAsync(int? id, CancellationToken cancellationToken)
    {
        if (id is not int eventId)
        {
            TempData["EventError"] = "The event could not be identified. Please try again.";
            return RedirectToPage("/Events/Index");
        }

        try
        {
            using var response = await eventsApi.DeleteAsync(eventId, cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                TempData["EventError"] = "That event could not be found. It may already be gone.";
                return RedirectToPage("/Events/Index");
            }

            if (!response.IsSuccessStatusCode)
            {
                EventRemoveFailedLog(logger, eventId, response.StatusCode, null);
                TempData["EventError"] = "The event could not be removed. Please try again.";
                return RedirectToPage("/Events/Details", new { id = eventId });
            }
        }
        catch (HttpRequestException ex)
        {
            EventRemoveUnreachableLog(logger, eventId, ex);
            TempData["EventError"] = "The event API could not be reached. Please try again later.";
            return RedirectToPage("/Events/Details", new { id = eventId });
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            EventRemoveTimeoutLog(logger, eventId, ex);
            TempData["EventError"] = "The event API request timed out. Please try again later.";
            return RedirectToPage("/Events/Details", new { id = eventId });
        }

        TempData["EventRemoved"] = "Event removed. You can restore it from the officer event list.";
        return RedirectToPage("/Events/Index");
    }
}
