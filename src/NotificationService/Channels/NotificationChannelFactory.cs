namespace NotificationService.Channels;

public sealed class NotificationChannelFactory
{
    private readonly IEnumerable<INotificationChannel> _channels;

    public NotificationChannelFactory(IEnumerable<INotificationChannel> channels)
        => _channels = channels;

    public IEnumerable<INotificationChannel> GetAll() => _channels;
}
