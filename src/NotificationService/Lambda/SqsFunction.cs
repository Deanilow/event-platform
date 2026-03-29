using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NotificationService.Services;
using Serilog;
using Serilog.Events;
using Shared.Configuration;
using Shared.Contracts;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace NotificationService.Lambda;

public sealed class SqsFunction
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static IServiceProvider? _serviceProvider;
    private static readonly SemaphoreSlim InitLock = new(1, 1);

    public async Task FunctionHandler(SQSEvent sqsEvent, ILambdaContext context)
    {
        var serviceProvider = await GetServiceProviderAsync();

        foreach (var record in sqsEvent.Records)
        {
            using var scope = serviceProvider.CreateScope();
            var processor = scope.ServiceProvider.GetRequiredService<NotificationProcessor>();

            try
            {
                var message = ParseMessage(record.Body);
                if (message is null)
                {
                    Log.Warning("Se omite el registro SQS porque no pudo interpretarse como EventCreatedMessage. MessageId: {MessageId}", record.MessageId);
                    continue;
                }

                await processor.ProcessAsync(message, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Fallo el procesamiento del registro SQS {MessageId}", record.MessageId);
                throw;
            }
        }
    }

    private static async Task<IServiceProvider> GetServiceProviderAsync()
    {
        if (_serviceProvider is not null)
        {
            return _serviceProvider;
        }

        await InitLock.WaitAsync();
        try
        {
            if (_serviceProvider is not null)
            {
                return _serviceProvider;
            }

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", "NotificationService")
                .WriteTo.Console(outputTemplate:
                    "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj} {Properties:j}{NewLine}{Exception}")
                .CreateLogger();

            var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? "Production";

            var configuration = new ConfigurationManager();
            configuration.SetBasePath(Directory.GetCurrentDirectory());
            configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: false);
            configuration.AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false);
            configuration.AddEnvironmentVariables();

            var secretsLoaded = await configuration.AddAwsSecretsIfConfiguredAsync();
            if (secretsLoaded)
            {
                Log.Information("Configuracion de NotificationService cargada desde AWS Secrets Manager");
            }

            var services = new ServiceCollection();
            services.AddSingleton<IConfiguration>(configuration);
            NotificationServiceComposition.AddNotificationCoreServices(services, configuration, isDevelopment: false);

            _serviceProvider = services.BuildServiceProvider();
            Log.Information("Bootstrap de NotificationService Lambda completado");
            return _serviceProvider;
        }
        finally
        {
            InitLock.Release();
        }
    }

    private static EventCreatedMessage? ParseMessage(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        var direct = TryDeserialize<EventCreatedMessage>(body);
        if (direct is not null && direct.EventId != Guid.Empty)
        {
            return direct;
        }

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        if (root.TryGetProperty("message", out var messageElement) && messageElement.ValueKind == JsonValueKind.Object)
        {
            var envelopeMessage = JsonSerializer.Deserialize<EventCreatedMessage>(messageElement.GetRawText(), JsonOptions);
            if (envelopeMessage is not null)
            {
                return envelopeMessage;
            }
        }

        if (root.TryGetProperty("Message", out var snsMessageElement))
        {
            if (snsMessageElement.ValueKind == JsonValueKind.String)
            {
                return ParseMessage(snsMessageElement.GetString() ?? string.Empty);
            }

            if (snsMessageElement.ValueKind == JsonValueKind.Object)
            {
                return ParseMessage(snsMessageElement.GetRawText());
            }
        }

        return null;
    }

    private static T? TryDeserialize<T>(string body)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonOptions);
        }
        catch
        {
            return default;
        }
    }
}
