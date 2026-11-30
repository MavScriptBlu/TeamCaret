using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace CCOS.Web.Services;

/// <summary>
/// The message an Add to cart button shows (CAR-92), drawn by Pages/Shared/_CartMessage.cshtml.
/// </summary>
public static class CartMessages
{
    /// <summary>TempData key for "Added to your cart" messages.</summary>
    public static string MessageKey => "CartMessage";

    /// <summary>TempData key for "couldn't add" messages.</summary>
    public static string ErrorKey => "CartError";

    /// <summary>Shown when the quantity box is empty, 0 or negative.</summary>
    public static string PickAQuantity => "Choose a quantity of 1 or more.";

    /// <summary>Shown when the API can't be reached, so stock or seats can't be checked.</summary>
    public static string TryAgainLater => "Your cart couldn't be updated right now. Please try again later.";

    /// <summary>
    /// Saves the right message for what happened, for the page to show after it reloads.
    /// </summary>
    /// <param name="tempData">The page's TempData.</param>
    /// <param name="result">What <see cref="Cart.Add"/> returned.</param>
    /// <param name="name">What was added, for example "Club T-Shirt".</param>
    /// <param name="quantity">How many the visitor asked for.</param>
    /// <param name="inCart">How many are in the cart now.</param>
    /// <param name="available">How many there are in all (stock or seats left).</param>
    public static void Put(ITempDataDictionary tempData, CartAddResult result, string name, int quantity, int inCart, int available)
    {
        switch (result)
        {
            case CartAddResult.Added:
                tempData[MessageKey] = $"Added {quantity} × {name} to your cart.";
                break;
            case CartAddResult.LimitedToAvailable:
                tempData[MessageKey] = available >= Cart.MaxPerLine
                    ? $"You can order up to {Cart.MaxPerLine} of one item at a time, so your cart now has {inCart} × {name}."
                    : $"Only {available} available, so your cart now has {inCart} × {name}.";
                break;
            default:
                tempData[ErrorKey] = available <= 0
                    ? $"{name} is sold out."
                    : available >= Cart.MaxPerLine
                        ? $"Your cart already has {Cart.MaxPerLine} × {name}, the most you can order at a time."
                        : $"Your cart already has all {available} available.";
                break;
        }
    }
}
