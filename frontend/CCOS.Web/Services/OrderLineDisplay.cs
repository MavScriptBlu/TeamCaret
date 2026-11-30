namespace CCOS.Web.Services;

/// <summary>Formats the product or ticket name shown on an order line.</summary>
public static class OrderLineDisplay
{
    /// <summary>Includes the event name for tickets; merchandise keeps its saved product name.</summary>
    public static string FormatName(string productName, string? eventName) =>
        string.IsNullOrWhiteSpace(eventName) ? productName : $"{eventName} – {productName}";
}
