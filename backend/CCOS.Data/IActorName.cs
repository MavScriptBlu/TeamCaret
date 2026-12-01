namespace CCOS.Data;

/// <summary>
/// The name of whoever is making the current change (CAR-122), so removing something or changing
/// an order's status can save who did it. The API fills it from the signed-in officer.
/// </summary>
public interface IActorName
{
    /// <summary>The person's name, or null when no one is signed in (sample data, tests).</summary>
    string? Name { get; }
}
