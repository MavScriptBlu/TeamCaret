namespace CCOS.Shared;

/// <summary>Order status values used by checkout, officer management, and persistence.</summary>
public static class OrderStatuses
{
    public static readonly string Pending = "Pending";
    public static readonly string Paid = "Paid";
    public static readonly string PickedUp = "Picked up";
    public static readonly string Canceled = "Canceled";
}