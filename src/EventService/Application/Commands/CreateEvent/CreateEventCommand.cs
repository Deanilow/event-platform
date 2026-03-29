using EventService.Application.DTOs;
using MediatR;

namespace EventService.Application.Commands.CreateEvent;

public sealed record CreateZoneRequest(
    string Name,
    decimal Price,
    int Capacity
);

public sealed record CreateEventCommand(
    string Name,
    DateTimeOffset Date,
    string Location,
    IEnumerable<CreateZoneRequest> Zones
) : IRequest<EventDto>;
