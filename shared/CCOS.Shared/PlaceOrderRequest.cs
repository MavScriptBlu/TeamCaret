using System.ComponentModel.DataAnnotations;

namespace CCOS.Shared;

/// <summary>
/// Request body for POST /api/orders (CAR-91): everything in the cart, merch and tickets together.
/// Only ids and quantities come in. Prices, names and stock are always looked up on the server,
/// so nobody can pick their own price by editing the request.
/// </summary>
/// <param name="Lines">What to buy. At least one line.</param>
public record PlaceOrderRequest(
    [Required(ErrorMessage = "Add at least one item to the order.")]
    [MinLength(1, ErrorMessage = "Add at least one item to the order.")]
    [MaxLength(PlaceOrderRequest.MaxLinesLimit, ErrorMessage = "An order can have at most {1} lines.")]
    IReadOnlyList<OrderLineRequest> Lines)
{
    // The attribute above needs a real constant, so the number lives here and stays private.
    private const int MaxLinesLimit = 50;

    /// <summary>The most lines one order can have. A real cart never gets close; this just stops junk requests.</summary>
    public static int MaxLines => MaxLinesLimit;
}

/// <summary>
/// One line of an order: a merch product or a ticket type, and how many. Ticket types are products
/// too, so both use ProductId, the same id the cart keeps (CAR-92).
/// </summary>
/// <param name="ProductId">The merch product id, or the ticket type id for tickets.</param>
/// <param name="Quantity">How many. 1 to 100.</param>
public record OrderLineRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Pick a product or ticket for every line.")]
    int ProductId,

    [Range(1, OrderLineRequest.MaxQuantityLimit, ErrorMessage = "Quantity must be from {1} to {2}.")]
    int Quantity)
{
    // The attribute above needs a real constant, so the number lives here and stays private.
    private const int MaxQuantityLimit = 100;

    /// <summary>The most of one thing a single line can ask for. The API and the cart both stop here.</summary>
    public static int MaxQuantity => MaxQuantityLimit;
}
