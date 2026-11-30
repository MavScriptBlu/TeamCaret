namespace CCOS.Shared;

/// <summary>An event and the live ticket registrations for its officer attendee page.</summary>
public sealed record EventAttendeesDto(
    int EventId,
    string EventName,
    IReadOnlyList<EventAttendeeDto> Attendees);