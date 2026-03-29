using Amazon;
using Amazon.DynamoDBv2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using NotificationService.Channels;
using NotificationService.Repositories;
using NotificationService.Services;

namespace NotificationService;

public static class NotificationServiceComposition
{
    public static void AddNotificationCoreServices(
        IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var awsRegion = configuration["AWS_REGION"] ?? "us-east-1";

        services.AddSingleton(configuration);
        services.AddSingleton<INotificationChannel, EmailChannel>();
        services.AddSingleton<INotificationChannel, SmsChannel>();
        services.AddSingleton<INotificationChannel, WhatsAppChannel>();
        services.AddSingleton<INotificationChannel, PushChannel>();
        services.AddSingleton<NotificationChannelFactory>();
        services.AddScoped<NotificationProcessor>();

        if (isDevelopment)
        {
            services.AddSingleton<IMongoClient>(_ =>
                new MongoClient(configuration["MongoDB:Connection"] ?? "mongodb://localhost:27017"));
            services.AddScoped<INotificationRepository, MongoNotificationRepository>();
            return;
        }

        services.AddSingleton<IAmazonDynamoDB>(_ =>
            new AmazonDynamoDBClient(RegionEndpoint.GetBySystemName(awsRegion)));
        services.AddScoped<INotificationRepository, DynamoNotificationRepository>();
    }
}
