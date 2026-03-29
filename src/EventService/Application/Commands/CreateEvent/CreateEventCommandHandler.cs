using Amazon.SQS;
using Amazon.SQS.Model;
using AutoMapper;
using EventService.Application.DTOs;
using EventService.Application.Interfaces;
using EventService.Domain.Exceptions;
using EventService.Domain.Interfaces;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using Shared.Contracts;
using System.Text.Json;

namespace EventService.Application.Commands.CreateEvent;

using EventEntity = EventService.Domain.Entities.Event;

public sealed class CreateEventCommandHandler : IRequestHandler<CreateEventCommand, EventDto>
{
    private readonly IEventRepository _eventRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly IAmazonSQS _sqsClient;
    private readonly ICacheService _cacheService;
    private readonly IMapper _mapper;

    public CreateEventCommandHandler(
        IEventRepository eventRepository,
        IUnitOfWork unitOfWork,
        IPublishEndpoint publishEndpoint,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        IAmazonSQS sqsClient,
        ICacheService cacheService,
        IMapper mapper)
    {
        _eventRepository = eventRepository;
        _unitOfWork = unitOfWork;
        _publishEndpoint = publishEndpoint;
        _configuration = configuration;
        _hostEnvironment = hostEnvironment;
        _sqsClient = sqsClient;
        _cacheService = cacheService;
        _mapper = mapper;
    }

    public async Task<EventDto> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        var correlationId = Guid.NewGuid();
        Log.Information("Creando evento {Name} | CorrelationId: {CorrelationId}", request.Name, correlationId);

        var @event = EventEntity.Create(request.Name, request.Date, request.Location);

        foreach (var zoneRequest in request.Zones)
            @event.AddZone(zoneRequest.Name, zoneRequest.Price, zoneRequest.Capacity);

        @event.Publish();

        await _eventRepository.AddAsync(@event, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(
                "El evento fue modificado por otro proceso simultaneo. Reintenta la operacion.");
        }

        var message = new EventCreatedMessage
        {
            EventId = @event.Id,
            Name = @event.Name,
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = correlationId
        };

        if (_hostEnvironment.IsDevelopment())
        {
            await _publishEndpoint.Publish(message, cancellationToken);
        }
        else
        {
            var queueUrl = _configuration["SQS:QueueUrl"]
                ?? throw new InvalidOperationException("SQS:QueueUrl no esta configurado.");
            var messageGroupId = _configuration["SQS:MessageGroupId"] ?? "event-created";

            await _sqsClient.SendMessageAsync(new SendMessageRequest
            {
                QueueUrl = queueUrl,
                MessageBody = JsonSerializer.Serialize(message),
                MessageGroupId = messageGroupId,
                MessageDeduplicationId = message.MessageId.ToString()
            }, cancellationToken);
        }

        await _cacheService.RemoveAsync("events:list", cancellationToken);

        Log.Information("Evento {EventId} creado y publicado | CorrelationId: {CorrelationId}",
            @event.Id, correlationId);

        return _mapper.Map<EventDto>(@event);
    }
}
