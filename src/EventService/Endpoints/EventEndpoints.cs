using EventService.Application.Commands.CreateEvent;
using EventService.Application.DTOs;
using EventService.Application.Queries.GetEvents;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EventService.Endpoints;

public static class EventEndpoints
{
    public static void MapEventEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/events")
            .WithTags("Events")
            .RequireAuthorization("AdminPolicy");

        group.MapGet("/", GetAllEvents)
            .WithName("GetAllEvents")
            .WithSummary("Buscar eventos publicados con multiples criterios (Admin only)")
            .Produces<IEnumerable<EventDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/{id:guid}", GetEventById)
            .WithName("GetEventById")
            .WithSummary("Get a single event by ID (Admin only)")
            .Produces<EventDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateEvent)
            .WithName("CreateEvent")
            .WithSummary("Create a new event with zones (Admin only)")
            .Produces<EventDto>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces<ValidationProblemDetails>(StatusCodes.Status400BadRequest)
            .Produces<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> GetAllEvents(
        [FromQuery] string? name,
        [FromQuery] string? location,
        [FromQuery] string? status,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? zoneName,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(new GetEventsQuery(name, location, status, fromDate, toDate, zoneName), ct);
        return Results.Ok(result);
    }

    private static async Task<IResult> GetEventById(Guid id, IMediator mediator, CancellationToken ct)
    {
        var result = await mediator.Send(new GetEventsQuery(), ct);
        var found = result.FirstOrDefault(e => e.Id == id);
        return found is null ? Results.NotFound() : Results.Ok(found);
    }

    private static async Task<IResult> CreateEvent(
        [FromBody] CreateEventCommand command,
        IMediator mediator,
        CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return Results.Created($"/events/{result.Id}", result);
    }
}
