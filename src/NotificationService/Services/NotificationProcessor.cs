using NotificationService.Channels;
using NotificationService.Repositories;
using Serilog;
using Shared.Contracts;

namespace NotificationService.Services;

public sealed class NotificationProcessor
{
    private readonly INotificationRepository _notificationRepository;
    private readonly NotificationChannelFactory _channelFactory;

    public NotificationProcessor(
        INotificationRepository notificationRepository,
        NotificationChannelFactory channelFactory)
    {
        _notificationRepository = notificationRepository;
        _channelFactory = channelFactory;
    }

    public async Task ProcessAsync(EventCreatedMessage message, CancellationToken cancellationToken = default)
    {
        if (await _notificationRepository.ExistsAsync(message.MessageId, cancellationToken))
        {
            Log.Warning(
                "Mensaje duplicado detectado. MessageId {MessageId} ya fue procesado. Se omite. | CorrelationId: {CorrelationId}",
                message.MessageId,
                message.CorrelationId);
            return;
        }

        Log.Information(
            "Procesando EventCreated para {EventName} | MessageId: {MessageId} | CorrelationId: {CorrelationId}",
            message.Name,
            message.MessageId,
            message.CorrelationId);

        var channels = _channelFactory.GetAll().ToList();
        var tasks = channels.Select(channel => SendWithResilienceAsync(channel, message, cancellationToken));
        await Task.WhenAll(tasks);

        await _notificationRepository.SaveProcessedAsync(message.MessageId, message.CorrelationId, cancellationToken);

        Log.Information(
            "Se despacharon los {Count} canales de notificacion para EventId {EventId} | CorrelationId: {CorrelationId}",
            channels.Count,
            message.EventId,
            message.CorrelationId);
    }

    private static async Task SendWithResilienceAsync(
        INotificationChannel channel,
        EventCreatedMessage message,
        CancellationToken cancellationToken)
    {
        try
        {
            await channel.SendAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "El canal {Channel} fallo para MessageId {MessageId}", channel.ChannelName, message.MessageId);
        }
    }
}
