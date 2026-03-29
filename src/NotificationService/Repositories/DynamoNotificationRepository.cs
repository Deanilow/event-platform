using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace NotificationService.Repositories;

public sealed class DynamoNotificationRepository : INotificationRepository
{
    private readonly IAmazonDynamoDB _dynamo;
    private readonly string _tableName;

    public DynamoNotificationRepository(IAmazonDynamoDB dynamo, IConfiguration configuration)
    {
        _dynamo = dynamo;
        _tableName = configuration["DYNAMODB_TABLE"] ?? "processed_messages";
    }

    public async Task<bool> ExistsAsync(Guid messageId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _dynamo.GetItemAsync(
                _tableName,
                new Dictionary<string, AttributeValue>
                {
                    ["MessageId"] = new AttributeValue { S = messageId.ToString() }
                },
                cancellationToken);

            return response.Item is not null && response.Item.Count > 0;
        }
        catch (ResourceNotFoundException ex)
        {
            Log.Error(ex,
                "No se encontro la tabla DynamoDB {TableName} al consultar el MessageId {MessageId}",
                _tableName, messageId);
            throw;
        }
    }

    public async Task SaveProcessedAsync(Guid messageId, Guid correlationId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _dynamo.PutItemAsync(new PutItemRequest
            {
                TableName = _tableName,
                ConditionExpression = "attribute_not_exists(MessageId)",
                Item = new Dictionary<string, AttributeValue>
                {
                    ["MessageId"] = new AttributeValue { S = messageId.ToString() },
                    ["CorrelationId"] = new AttributeValue { S = correlationId.ToString() },
                    ["ProcessedAt"] = new AttributeValue { S = DateTimeOffset.UtcNow.ToString("O") }
                }
            }, cancellationToken);
        }
        catch (ConditionalCheckFailedException)
        {
            Log.Warning("La validacion condicional de DynamoDB fallo. MessageId {MessageId} ya existe", messageId);
        }
        catch (ResourceNotFoundException ex)
        {
            Log.Error(ex,
                "No se encontro la tabla DynamoDB {TableName} al guardar el MessageId {MessageId}",
                _tableName, messageId);
            throw;
        }
    }
}
