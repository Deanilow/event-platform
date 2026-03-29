using EventService.Application.DTOs;
using MediatR;

namespace EventService.Application.Queries.GetEvents;

public sealed record GetEventsQuery(
    string? Name = null,
    string? Location = null,
    string? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null,
    string? ZoneName = null
) : IRequest<IEnumerable<EventDto>>;
