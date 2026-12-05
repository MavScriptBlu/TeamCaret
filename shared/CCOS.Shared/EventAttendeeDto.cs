namespace CCOS.Shared;

/// <summary>One grouped set of live tickets shown on an officer's attendee list.</summary>
public sealed record EventAttendeeDto(string Name, string TicketName, string OrderStatus, int Quantity);