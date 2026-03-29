namespace EventService.Application.DTOs;

public sealed record ZoneDto(
    Guid Id,
    string Name,
    decimal Price,
    int Capacity
);

public sealed record EventDto(
    Guid Id,
    string Name,
    DateTimeOffset Date,
    string Location,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyCollection<ZoneDto> Zones
);
