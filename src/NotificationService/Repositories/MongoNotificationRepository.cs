using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Serilog;

namespace NotificationService.Repositories;

public sealed class MongoNotificationRepository : INotificationRepository
{
    private readonly IMongoCollection<ProcessedMessage> _collection;

    public MongoNotificationRepository(IMongoClient client)
    {
        var db = client.GetDatabase("notifications");
        _collection = db.GetCollection<ProcessedMessage>("processed_messages");

        var indexKeys = Builders<ProcessedMessage>.IndexKeys.Ascending(x => x.MessageId);
        var indexOptions = new CreateIndexOptions { Unique = true, Name = "unique_message_id" };
        _collection.Indexes.CreateOne(new CreateIndexModel<ProcessedMessage>(indexKeys, indexOptions));
    }

    public async Task<bool> ExistsAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        var filter = Builders<ProcessedMessage>.Filter.Eq(x => x.MessageId, messageId);
        var count = await _collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        return count > 0;
    }

    public async Task SaveProcessedAsync(Guid messageId, Guid correlationId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _collection.InsertOneAsync(new ProcessedMessage
            {
                MessageId = messageId,
                CorrelationId = correlationId,
                ProcessedAt = DateTimeOffset.UtcNow
            }, cancellationToken: cancellationToken);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            Log.Warning("Clave duplicada en SaveProcessed para MessageId {MessageId}: condicion de carrera detectada en la base de datos", messageId);
        }
    }
}

internal sealed class ProcessedMessage
{
    [BsonId]
    public ObjectId Id { get; set; }
    public Guid MessageId { get; set; }
    public Guid CorrelationId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
