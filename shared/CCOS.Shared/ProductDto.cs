namespace CCOS.Shared;

/// <summary>
/// A product as returned by GET /api/products (see docs/Jira-Archive/CAR-1_Product_CRUD_Design.md).
/// "DTO" means data transfer object: a plain package of fields sent between the API and the website.
/// </summary>
/// <param name="MemberPrice">
/// Null when the caller may not see member pricing. Per the CAR-1 design, customer-facing
/// responses only include it for a current member.
/// </param>
/// <param name="PhotoUpdatedAtUtc">
/// When an officer last uploaded a photo for this product (CAR-111), or null when there's no
/// uploaded photo and the website falls back to the name-matched merch photos.
/// </param>
public record ProductDto(
    int ProductId,
    string Category,
    string Name,
    string? Description,
    decimal Price,
    decimal? MemberPrice,
    int StockQuantity,
    bool IsActive,
    DateTime? PhotoUpdatedAtUtc = null)
{
    /// <summary>Who removed it, as their name was then (CAR-122). Null while it's in the list.</summary>
    public string? RemovedByName { get; init; }

    /// <summary>When it was removed, in UTC (CAR-122). Null while it's in the list.</summary>
    public DateTime? RemovedAtUtc { get; init; }
}
