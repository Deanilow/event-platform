using MassTransit;
using NotificationService.Services;
using Shared.Contracts;

namespace NotificationService.Consumers;

public sealed class EventCreatedConsumer : IConsumer<EventCreatedMessage>
{
    private readonly NotificationProcessor _processor;

    public EventCreatedConsumer(NotificationProcessor processor)
    {
        _processor = processor;
    }

    public Task Consume(ConsumeContext<EventCreatedMessage> context)
    {
        return _processor.ProcessAsync(context.Message, context.CancellationToken);
    }
}
