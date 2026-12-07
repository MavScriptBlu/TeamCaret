namespace CCOS.Data.Entities;

/// <summary>
/// A place where events are held.
/// </summary>
public class Venue : IRemovable
{
    public int VenueId { get; set; }
    public string Name { get; set; } = null!;

    /// <summary>How many people the room holds.</summary>
    public int Capacity { get; set; }

    /// <summary>False means the venue was deactivated (soft deleted).</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Who removed it, as their name was then (CAR-122). Null while it's in the list.</summary>
    public string? RemovedByName { get; set; }

    /// <summary>When it was removed, in UTC (CAR-122). Null while it's in the list.</summary>
    public DateTime? RemovedAtUtc { get; set; }

    public VenueAddress? Address { get; set; }
    public ICollection<Event> Events { get; set; } = new List<Event>();
}
