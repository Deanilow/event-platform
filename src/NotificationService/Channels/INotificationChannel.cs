using Shared.Contracts;

namespace NotificationService.Channels;

public interface INotificationChannel
{
    string ChannelName { get; }
    Task SendAsync(EventCreatedMessage message, CancellationToken cancellationToken = default);
}
