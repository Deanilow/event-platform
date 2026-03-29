using Amazon;
using Amazon.SQS;
using Amazon.Lambda.AspNetCoreServer.Hosting;
using EventService.Application.Commands.CreateEvent;
using EventService.Application.Common;
using EventService.Application.Interfaces;
using EventService.Domain.Interfaces;
using EventService.Endpoints;
using EventService.Infrastructure.Cache;
using EventService.Infrastructure.Messaging;
using EventService.Infrastructure.Persistence;
using EventService.Infrastructure.Persistence.Repositories;
using EventService.Infrastructure.Seeding;
using EventService.Middleware;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using Shared.Configuration;
using System.Text;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "EventService")
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{Service}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

try
{
    Log.Information("Punto de arranque 1: creando builder");
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();
    var isRunningInLambda = !string.IsNullOrWhiteSpace(
        Environment.GetEnvironmentVariable("AWS_LAMBDA_FUNCTION_NAME"));
    var skipSecrets = builder.Configuration.GetValue<bool?>("StartupProbe:SkipSecrets") ?? false;

    Log.Information(
        "Punto de arranque 2: entorno detectado | Environment={Environment} | IsLambda={IsLambda} | SkipSecrets={SkipSecrets}",
        builder.Environment.EnvironmentName,
        isRunningInLambda,
        skipSecrets);

    if (!skipSecrets)
    {
        Log.Information("Punto de arranque 3: cargando configuracion de AWS Secrets Manager");
        var secretsLoaded = await builder.Configuration.AddAwsSecretsIfConfiguredAsync();
        if (secretsLoaded)
            Log.Information("Configuracion de EventService cargada desde AWS Secrets Manager");
        else
            Log.Information("No se cargo configuracion desde AWS Secrets Manager");
    }
    else
    {
        Log.Information("Punto de arranque 3: omitiendo carga de AWS Secrets Manager");
    }

    if (!builder.Environment.IsDevelopment())
    {
        builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);
    }

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(
            builder.Configuration.GetConnectionString("Postgres"),
            npgsql => npgsql.EnableRetryOnFailure(3)));

    builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
    builder.Services.AddScoped<IEventRepository, EventRepository>();

    builder.Services.AddStackExchangeRedisCache(options =>
        options.Configuration = builder.Configuration["Redis:Connection"]);
    builder.Services.AddScoped<ICacheService, RedisCacheService>();

    var awsRegion = builder.Configuration["AWS_REGION"] ?? "us-east-1";
    builder.Services.AddSingleton<IAmazonSQS>(_ =>
        new AmazonSQSClient(RegionEndpoint.GetBySystemName(awsRegion)));

    builder.Services.AddMediatR(cfg =>
        cfg.RegisterServicesFromAssemblyContaining<CreateEventCommand>());
    builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationPipelineBehavior<,>));

    builder.Services.AddValidatorsFromAssemblyContaining<CreateEventCommandValidator>();
    builder.Services.AddAutoMapper(typeof(MappingProfile).Assembly);

    Log.Information("Punto de arranque 4: configurando transporte de mensajes");
    MassTransitConfig.ConfigureMassTransit(builder);

    var jwtKey = builder.Configuration["JWT:Key"]
        ?? throw new InvalidOperationException("JWT:Key is not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = false,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["JWT:Issuer"],
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminPolicy", policy =>
            policy.RequireAuthenticatedUser()
                  .RequireRole("Admin"));
    });

    var allowedOrigins = builder.Environment.IsDevelopment()
        ? new[] { "http://localhost:3000", "http://localhost:5173" }
        : new[] { "https://dym0z0ec1m2fd.cloudfront.net" };

    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());
    });

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "Event Platform API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new()
        {
            Name = "Authorization",
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = Microsoft.OpenApi.Models.ParameterLocation.Header,
            Description = "Enter your JWT token."
        });
        c.AddSecurityRequirement(new()
        {
            {
                new() { Reference = new() { Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme, Id = "Bearer" } },
                Array.Empty<string>()
            }
        });
    });

    Log.Information("Punto de arranque 5: construyendo aplicacion");
    var app = builder.Build();
    Log.Information("Punto de arranque 6: aplicacion construida");

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DataSeeder.SeedAsync(db);

    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseSerilogRequestLogging(opts =>
    {
        opts.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set(
                "CorrelationId",
                httpContext.Request.Headers["X-Correlation-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString());
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
        };
    });

    var swaggerEnabled = app.Environment.IsDevelopment()
        || builder.Configuration.GetValue<bool>("Swagger:Enabled");

    if (swaggerEnabled)
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapEventEndpoints();
    app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "EventService" }))
       .WithTags("Health");

    Log.Information("Punto de arranque 7: iniciando host de la aplicacion");
    if (isRunningInLambda)
    {
        Log.Information("EventService iniciando en AWS Lambda");
    }
    else
    {
        Log.Information("EventService iniciando en {Urls}", string.Join(", ", app.Urls));
    }
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "EventService finalizo de forma inesperada");
}
finally
{
    Log.CloseAndFlush();
}
