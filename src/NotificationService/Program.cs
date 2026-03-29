using Amazon;
using Amazon.DynamoDBv2;
using MassTransit;
using NotificationService;
using NotificationService.Consumers;
using Serilog;
using Serilog.Events;
using Shared.Configuration;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("MassTransit", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "NotificationService")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Services.AddSerilog();
    var secretsLoaded = await builder.Configuration.AddAwsSecretsIfConfiguredAsync();
    if (secretsLoaded)
        Log.Information("Configuracion de NotificationService cargada desde AWS Secrets Manager");

    var env = builder.Environment;
    var config = builder.Configuration;
    var awsRegion = config["AWS_REGION"] ?? "us-east-1";
    var dynamoTable = config["DYNAMODB_TABLE"] ?? "processed_messages";

    NotificationServiceComposition.AddNotificationCoreServices(
        builder.Services,
        config,
        env.IsDevelopment());

    builder.Services.AddMassTransit(x =>
    {
        x.AddConsumer<EventCreatedConsumer>();

        if (env.IsDevelopment())
        {
            x.UsingRabbitMq((ctx, cfg) =>
            {
                cfg.Host(
                    config["RabbitMQ:Host"] ?? "localhost",
                    config["RabbitMQ:VHost"] ?? "/",
                    h =>
                    {
                        h.Username(config["RabbitMQ:User"] ?? "guest");
                        h.Password(config["RabbitMQ:Pass"] ?? "guest");
                    });

                cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(1)));
                cfg.UseCircuitBreaker(cb =>
                {
                    cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                    cb.TripThreshold = 15;
                    cb.ActiveThreshold = 10;
                    cb.ResetInterval = TimeSpan.FromMinutes(5);
                });
                cfg.ConfigureEndpoints(ctx);
            });

            return;
        }

        x.UsingAmazonSqs((ctx, cfg) =>
        {
            cfg.Host(awsRegion, h => { });
            cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(1)));
            cfg.UseCircuitBreaker(cb =>
            {
                cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                cb.TripThreshold = 15;
                cb.ActiveThreshold = 10;
                cb.ResetInterval = TimeSpan.FromMinutes(5);
            });
            cfg.ConfigureEndpoints(ctx);
        });
    });

    var host = builder.Build();

    Log.Information(
        "NotificationService iniciando en {Environment} | Transporte: {Transport} | Almacen: {Store}",
        env.EnvironmentName,
        env.IsDevelopment() ? "RabbitMQ" : $"AmazonSQS ({awsRegion})",
        env.IsDevelopment() ? "MongoDB" : $"DynamoDB ({dynamoTable})");
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "NotificationService finalizo de forma inesperada");
}
finally
{
    Log.CloseAndFlush();
}
