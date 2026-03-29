namespace NotificationService.Repositories;

public interface INotificationRepository
{
    Task<bool> ExistsAsync(Guid messageId, CancellationToken cancellationToken = default);
    Task SaveProcessedAsync(Guid messageId, Guid correlationId, CancellationToken cancellationToken = default);
}
