using Serilog;
using Shared.Contracts;

namespace NotificationService.Channels;

public sealed class EmailChannel : INotificationChannel
{
    public string ChannelName => "Email";

    public Task SendAsync(EventCreatedMessage msg, CancellationToken cancellationToken = default)
    {
        Log.Information(
            "[EMAIL SIMULADO] Evento: {Name} | Para: admin@demo.com | EventId: {EventId} | CorrelationId: {CorrelationId}",
            msg.Name, msg.EventId, msg.CorrelationId);
        return Task.CompletedTask;
    }
}

public sealed class SmsChannel : INotificationChannel
{
    public string ChannelName => "SMS";

    public Task SendAsync(EventCreatedMessage msg, CancellationToken cancellationToken = default)
    {
        Log.Information(
            "[SMS SIMULADO] Evento creado: {Name} en {Date} | CorrelationId: {CorrelationId}",
            msg.Name, msg.OccurredAt.ToString("yyyy-MM-dd HH:mm"), msg.CorrelationId);
        return Task.CompletedTask;
    }
}

public sealed class WhatsAppChannel : INotificationChannel
{
    public string ChannelName => "WhatsApp";

    public Task SendAsync(EventCreatedMessage msg, CancellationToken cancellationToken = default)
    {
        Log.Information(
            "[WHATSAPP SIMULADO] Nuevo evento: {Name} | EventId: {EventId} | CorrelationId: {CorrelationId}",
            msg.Name, msg.EventId, msg.CorrelationId);
        return Task.CompletedTask;
    }
}

public sealed class PushChannel : INotificationChannel
{
    public string ChannelName => "Push";

    public Task SendAsync(EventCreatedMessage msg, CancellationToken cancellationToken = default)
    {
        Log.Information(
            "[PUSH SIMULADO] Notificacion: Nuevo evento {Name} el {Date} | CorrelationId: {CorrelationId}",
            msg.Name, msg.OccurredAt.ToString("yyyy-MM-dd HH:mm"), msg.CorrelationId);
        return Task.CompletedTask;
    }
}
