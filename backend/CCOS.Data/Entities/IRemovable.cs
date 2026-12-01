namespace CCOS.Data.Entities;

/// <summary>
/// Something officers remove (soft delete) and restore: products, events and venues. Saving it
/// with IsActive turned off records who removed it and when, and restoring it clears that (CAR-122).
/// </summary>
public interface IRemovable
{
    /// <summary>False means it was removed (soft deleted).</summary>
    bool IsActive { get; set; }

    /// <summary>The name of whoever removed it, as it was then. Null while it's in the list.</summary>
    string? RemovedByName { get; set; }

    /// <summary>When it was removed (UTC). Null while it's in the list.</summary>
    DateTime? RemovedAtUtc { get; set; }
}
