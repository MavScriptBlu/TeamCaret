using CCOS.Data;
using CCOS.Data.Entities;
using CCOS.Shared;
using Microsoft.EntityFrameworkCore;

namespace CCOS.Repositories;

/// <summary>Reads live attendee rows and counts for officer event pages.</summary>
public sealed class EventAttendeeRepository(AppDbContext db)
{
    public Task<IReadOnlyList<EventAttendeeDto>> ListForEventAsync(int eventId) =>
        ListForEventAsync(eventId, CancellationToken.None);

    public async Task<IReadOnlyList<EventAttendeeDto>> ListForEventAsync(
        int eventId,
        CancellationToken cancellationToken)
    {
        return await GoingRegistrations()
            .Where(registration => registration.EventId == eventId)
            .OrderBy(registration => registration.OrderLine.Order.Customer.LastName)
            .ThenBy(registration => registration.OrderLine.Order.Customer.FirstName)
            .ThenBy(registration => registration.TicketRegistrationId)
            .Select(registration => new EventAttendeeDto(
                registration.OrderLine.Order.Customer.FirstName + " " + registration.OrderLine.Order.Customer.LastName,
                registration.OrderLine.ProductNameSnapshot,
                registration.OrderLine.Order.Status))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Counts the number of live ticket registrations for each event.
    /// </summary>
    public Task<IReadOnlyDictionary<int, int>> CountGoingByEventAsync() =>
        CountGoingByEventAsync(CancellationToken.None);

    /// <summary>
    /// Counts the number of live ticket registrations for each event.
    /// </summary>
    /// <param name="cancellationToken">Lets the caller cancel the database query.</param>
    public async Task<IReadOnlyDictionary<int, int>> CountGoingByEventAsync(
        CancellationToken cancellationToken)
    {
        var counts = await GoingRegistrations()
            .GroupBy(registration => registration.EventId)
            .Select(group => new { EventId = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        return counts.ToDictionary(count => count.EventId, count => count.Count);
    }

    /// <summary>
    /// Returns ONLY the ticket registrations that are "going" (purchased and not canceled).
    /// </summary>
    private IQueryable<TicketRegistration> GoingRegistrations() => db.TicketRegistrations
        .AsNoTracking()
        .Where(registration =>
            registration.Status == RegistrationStatus.Purchased
            && registration.OrderLine.Order.Status != OrderStatuses.Canceled);
}