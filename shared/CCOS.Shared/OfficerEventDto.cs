namespace CCOS.Shared;

/// <summary>An event and its live seat count for the officer event list.</summary>
public sealed record OfficerEventDto(EventDto Event, int GoingCount);