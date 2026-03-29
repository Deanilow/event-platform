using MassTransit;

namespace EventService.Infrastructure.Messaging;

public static class MassTransitConfig
{
    public static void ConfigureMassTransit(WebApplicationBuilder builder)
    {
        var skipMessaging = builder.Configuration.GetValue<bool?>("StartupProbe:SkipMessaging") ?? false;
        var awsRegion = builder.Configuration["AWS_REGION"] ?? "us-east-1";

        if (skipMessaging)
        {
            Serilog.Log.Information("Se omite la configuracion de MassTransit por StartupProbe:SkipMessaging");
            return;
        }

        builder.Services.AddMassTransit(x =>
        {
            if (builder.Environment.IsDevelopment())
            {
                x.UsingRabbitMq((ctx, cfg) =>
                {
                    cfg.Host(
                        builder.Configuration["RabbitMQ:Host"] ?? "localhost",
                        builder.Configuration["RabbitMQ:VHost"] ?? "/",
                        h =>
                        {
                            h.Username(builder.Configuration["RabbitMQ:User"] ?? "guest");
                            h.Password(builder.Configuration["RabbitMQ:Pass"] ?? "guest");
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
    }
}
