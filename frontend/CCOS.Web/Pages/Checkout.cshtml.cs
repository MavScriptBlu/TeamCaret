using System.Net;
using System.Text.Json;
using CCOS.Shared;
using CCOS.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CCOS.Web.Pages;

/// <summary>
/// Checkout (/Checkout, CAR-93): one last look at the cart, then "Place order" sends it to
/// POST /api/orders (CAR-91). Reserve now, pay in person: no online payment (CAR-87).
/// Signing in is required, because the order belongs to a customer; a visitor who isn't signed in
/// goes to Log in and comes back here, with the same cart.
/// </summary>
[Authorize]
public class CheckoutModel(
    ProductsApiClient productsApi,
    EventsApiClient eventsApi,
    OrdersApiClient ordersApi,
    ILogger<CheckoutModel> logger) : PageModel
{
    // Log messages made once up front (CA1848), the same way as the event page.
    private static readonly Action<ILogger, Exception?> PlaceOrderFailedLog =
        LoggerMessage.Define(LogLevel.Error, new EventId(1, nameof(PlaceOrderFailedLog)),
            "Couldn't place an order with CCOS.Api.");

    private static readonly Action<ILogger, int, Exception?> PlaceOrderUnexpectedAnswerLog =
        LoggerMessage.Define<int>(LogLevel.Error, new EventId(2, nameof(PlaceOrderUnexpectedAnswerLog)),
            "CCOS.Api answered {StatusCode} when placing an order.");

    private static readonly Action<ILogger, Exception?> CartLoadFailedLog =
        LoggerMessage.Define(LogLevel.Error, new EventId(3, nameof(CartLoadFailedLog)),
            "Couldn't load the cart's items from CCOS.Api for checkout.");

    /// <summary>TempData key that carries the placed order to the confirmation page.</summary>
    public static string PlacedOrderKey => "PlacedOrder";

    /// <summary>Shown when the API can't be reached or answers with an error we didn't expect.</summary>
    public static string CouldNotPlace => "We couldn't place your order right now. Your cart is still saved, so please try again in a few minutes.";

    /// <summary>Shown when the API turns the order down as invalid (400), where waiting won't help.</summary>
    public static string CouldNotAccept => "Your order couldn't be placed as it is. Check the quantities in your cart, then try again.";

    /// <summary>TempData key for the note shown when the order's total differs from the checkout page's total.</summary>
    public static string TotalChangedKey => "OrderTotalChanged";

    /// <summary>Shown when the cart changed while it was checked again, so the order wasn't sent.</summary>
    public static string CartChanged => "Your cart changed since you last looked. Check it below, then place your order again.";

    private readonly CartLoader _loader = new(productsApi, eventsApi);

    /// <summary>The cart's lines, ready to show.</summary>
    public IReadOnlyList<CartLine> Lines { get; private set; } = [];

    /// <summary>What was taken out or lowered while the cart was checked again.</summary>
    public IReadOnlyList<string> Notices { get; private set; } = [];

    /// <summary>The order total.</summary>
    public decimal Total => Lines.Sum(line => line.LineTotal);

    /// <summary>The order total as text, for example "$45.00".</summary>
    public string TotalText => Money.Format(Total);

    /// <summary>Why the order wasn't placed, or null.</summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>The key of the cart line that stopped the order (sold out, members only), so the page can mark it.</summary>
    public string? ProblemKey { get; private set; }

    /// <summary>
    /// The quantities the checkout page showed, by cart line key, sent back with Place order
    /// (CAR-107). If the cart no longer matches them, the order isn't placed and the page shows the
    /// cart again, so nobody orders a quantity they didn't see. Empty when the form didn't send them.
    /// </summary>
    [BindProperty]
    public Dictionary<string, int> Seen { get; set; } = [];

    /// <summary>True when the cart couldn't be loaded, so there's nothing to show or place.</summary>
    public bool LoadFailed { get; private set; }

    /// <summary>
    /// Shows the cart one more time. An empty cart goes back to the Cart page.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var cart = HttpContext.GetCart();
        if (cart.IsEmpty)
        {
            return RedirectToPage("/Cart");
        }

        var loaded = await LoadAsync(cart, cancellationToken);
        if (loaded is null)
        {
            return Page();
        }

        return Lines.Count == 0 ? RedirectToPage("/Cart") : Page();
    }

    /// <summary>
    /// The Place order button. Checks the cart again first; if anything changed (sold out, lowered),
    /// nothing is sent and the visitor looks again. Otherwise the order goes to the API. Placed:
    /// the cart is emptied and the confirmation page shows the order. Refused: the cart stays and
    /// the message says which item to change.
    /// </summary>
    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var cart = HttpContext.GetCart();
        if (cart.IsEmpty)
        {
            return RedirectToPage("/Cart");
        }

        var loaded = await LoadAsync(cart, cancellationToken);
        if (loaded is null)
        {
            ErrorMessage = CouldNotPlace;
            return Page();
        }

        if (Lines.Count == 0)
        {
            return RedirectToPage("/Cart");
        }

        if (loaded.Changed || !MatchesWhatWasShown())
        {
            ErrorMessage = CartChanged;
            return Page();
        }

        var response = await SendOrderAsync(cart, cancellationToken);
        if (response is null)
        {
            ErrorMessage = CouldNotPlace;
            return Page();
        }

        return Answer(response, cart);
    }

    // True when the cart's lines and quantities are the ones the page showed (or the page sent none).
    private bool MatchesWhatWasShown() =>
        Seen.Count == 0
        || (Seen.Count == Lines.Count
            && Lines.All(line => Seen.TryGetValue(line.Key, out var shown) && shown == line.Quantity));

    // Sends the cart's ids and quantities to the order API. Null when the API couldn't be reached.
    private async Task<PlaceOrderResponse?> SendOrderAsync(Cart cart, CancellationToken cancellationToken)
    {
        PlaceOrderRequest request = new PlaceOrderRequest(cart.Items
            .Select(item => new OrderLineRequest(item.ProductId, item.Quantity))
            .ToList());

        try
        {
            return await ordersApi.PlaceAsync(request, cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            PlaceOrderFailedLog(logger, ex);
            return null;
        }
    }

    // What the page does with the API's answer: confirmation, Log in again, or a message on this page.
    private IActionResult Answer(PlaceOrderResponse response, Cart cart)
    {
        if (response.Order is OrderDto order)
        {
            HttpContext.ClearCart();
            TempData[PlacedOrderKey] = JsonSerializer.Serialize(order);
            // The page works out member prices from the sign-in, which can be out of date; the API
            // checks membership fresh. If the totals differ, the confirmation page says so.
            if (order.TotalAmount != Total)
            {
                TempData[TotalChangedKey] = TotalChangedNote(Total, order.TotalAmount);
            }

            return RedirectToPage("/Checkout/Confirmation");
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // The sign-in ran out while the page was open. Log in again and come back; the cart stays.
            return RedirectToPage("/Account/Login", new { returnUrl = "/Checkout", loginFirst = true });
        }

        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.Forbidden)
        {
            var problemItem = cart.Items.FirstOrDefault(item => item.ProductId == response.ProblemProductId);
            ProblemKey = Lines.FirstOrDefault(line => line.Key == problemItem?.Key)?.Key;
            ErrorMessage = ProblemMessage(response.Message);
            return Page();
        }

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            // Waiting won't help with a request the API can't accept, so don't say "try again later".
            ErrorMessage = CouldNotAccept;
            return Page();
        }

        PlaceOrderUnexpectedAnswerLog(logger, (int)response.StatusCode, null);
        ErrorMessage = CouldNotPlace;
        return Page();
    }

    /// <summary>
    /// The note on the confirmation page when the order's total isn't what the checkout page showed,
    /// for example because a membership started or ran out since signing in.
    /// </summary>
    /// <param name="pageTotal">The total the checkout page showed.</param>
    /// <param name="orderTotal">The total the order was saved with.</param>
    public static string TotalChangedNote(decimal pageTotal, decimal orderTotal) =>
        $"Your order total is {Money.Format(orderTotal)}, not the {Money.Format(pageTotal)} shown at checkout, because prices are checked again when you order (for example, if your membership changed).";

    /// <summary>
    /// The sentence shown when the API refused the order: the API's own sentence as is, since it
    /// already names the item and says what to do (CAR-91, #215). The page outlines the cart line
    /// too. A general sentence covers an answer with no sentence.
    /// </summary>
    /// <param name="apiMessage">The API's "detail" sentence, or null.</param>
    public static string ProblemMessage(string? apiMessage) =>
        string.IsNullOrWhiteSpace(apiMessage)
            ? "Something in your cart isn't available anymore. Check your cart, then try again."
            : apiMessage;

    // Loads and checks the cart, saving it when something was taken out or lowered. Null when the
    // API couldn't be reached (LoadFailed is then set).
    private async Task<CartLoadResult?> LoadAsync(Cart cart, CancellationToken cancellationToken)
    {
        CartLoadResult loaded;
        try
        {
            loaded = await _loader.LoadAsync(cart, User.IsCurrentMember(), cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            CartLoadFailedLog(logger, ex);
            LoadFailed = true;
            return null;
        }

        if (loaded.Changed)
        {
            HttpContext.SaveCart(cart);
        }

        Lines = loaded.Lines;
        Notices = loaded.Notices;
        return loaded;
    }
}
