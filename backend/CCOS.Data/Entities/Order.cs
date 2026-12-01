using CCOS.Shared;

namespace CCOS.Data.Entities;

/// <summary>
/// One purchase. The items bought are in OrderLines. Placed through OrderRepository (CAR-91),
/// which holds the stock and seats in the same transaction.
/// </summary>
public class Order
{
    public int OrderId { get; set; }

    /// <summary>Who placed the order (CAR-91). Matches the ERD: a customer places many orders.</summary>
    public int CustomerId { get; set; }

    public DateTime OrderDate { get; set; }

    /// <summary>One of Pending, Paid, Picked up or Canceled (the database rejects anything else).</summary>
    public string Status { get; set; } = "Pending";

    public decimal TotalAmount { get; set; }
    public uint RowVersion { get; set; }

    /// <summary>
    /// Who last changed the status (marked it paid or picked up, or canceled it), as their name was
    /// then (CAR-122). Null until the status first changes.
    /// </summary>
    public string? StatusChangedByName { get; set; }

    /// <summary>When the status last changed, in UTC (CAR-122). Null until it first changes.</summary>
    public DateTime? StatusChangedAtUtc { get; set; }

    public Customer Customer { get; set; } = null!;
    public ICollection<OrderLine> OrderLines { get; set; } = new List<OrderLine>();

    public bool TryTransitionTo(string nextStatus)
    {
        bool allowed =
            (Status == OrderStatuses.Pending
                && (nextStatus == OrderStatuses.Paid || nextStatus == OrderStatuses.Canceled))
            || (Status == OrderStatuses.Paid
                && (nextStatus == OrderStatuses.PickedUp || nextStatus == OrderStatuses.Canceled));

        if (!allowed)
        {
            return false;
        }

        Status = nextStatus;
        return true;
    }
}
