using System.Globalization;
using CCOS.Web.Pages.Events;

namespace CCOS.Web.Services;

/// <summary>
/// The "who did it" line on officer pages (CAR-122), for example
/// "Removed by Officer Sample · Nov 30, 2026 3:12 PM", in club (Central) time.
/// </summary>
public static class WhoDidIt
{
    /// <summary>
    /// The line for an action, or null when it hasn't happened. With no name (saved before
    /// CAR-122, or by sample data), just the action and the time.
    /// </summary>
    /// <param name="action">What was done, like "Removed" or "Marked paid".</param>
    /// <param name="name">Who did it, as their name was then.</param>
    /// <param name="atUtc">When, in UTC.</param>
    public static string? Line(string action, string? name, DateTime? atUtc)
    {
        if (atUtc is null)
        {
            return null;
        }

        string when = ClubTime.ToClubTime(atUtc.Value).ToString("MMM d, yyyy h:mm tt", CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(name) ? $"{action} {when}" : $"{action} by {name} · {when}";
    }

    /// <summary>What an officer did to put an order in this status: Marked paid, Marked picked up or Canceled.</summary>
    /// <param name="status">The order's status.</param>
    public static string OrderAction(string status) => status switch
    {
        "Paid" => "Marked paid",
        "Picked up" => "Marked picked up",
        "Canceled" => "Canceled",
        _ => "Changed",
    };
}
