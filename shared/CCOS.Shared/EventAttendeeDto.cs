namespace CCOS.Shared;

/// <summary>One live ticket registration shown on an officer's attendee list.</summary>
public sealed record EventAttendeeDto(string Name, string TicketName, string OrderStatus);