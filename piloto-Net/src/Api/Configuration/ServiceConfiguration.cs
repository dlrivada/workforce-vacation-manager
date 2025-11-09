using Microsoft.Extensions.Caching.Distributed;
using VacationApi.Data;
using VacationApi.Domain.Repositories;
using VacationApi.Infrastructure.Repositories;
using VacationApi.Services;
using VacationApi.Services.Decorators;
using VacationApi.CQRS;
using VacationApi.CQRS.Commands;
using VacationApi.CQRS.Handlers;
using VacationApi.Models;
using VacationApi.Hypermedia;

namespace VacationApi.Configuration;

/// <summary>
/// Extension methods for configuring vacation allocation services and dependencies.
/// Uses Scrutor for decorator pattern implementation.
/// </summary>
public static class ServiceConfiguration
{
    /// <summary>
    /// Registers vacation services with decorator chain for cross-cutting concerns.
    /// Decorator order: Core → ErrorHandling → Validation → CircuitBreaker → Retry → Caching → Metrics → Logging → Auditing → RateLimiting
    /// </summary>
    /// <param name="services">Service collection to configure.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>Configured service collection for method chaining.</returns>
    public static IServiceCollection AddVacationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQL") ??
            "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

        // Register database initializer
        services.AddSingleton<DatabaseInitializer>(provider =>
            new DatabaseInitializer(connectionString, provider.GetRequiredService<ILogger<DatabaseInitializer>>()));

        // Register repository with connection string
        services.AddScoped<IVacationRepository>(provider =>
            new VacationRepository(connectionString));

        // Register core service with Scrutor - this becomes the implementation
        services.AddScoped<IVacationService, VacationService>();

        // Decorate with cross-cutting concerns using Scrutor
        // Decorator order (inside-out): Core → ErrorHandling → Validation → CircuitBreaker → Retry → Caching → Metrics → Logging → Auditing → RateLimiting
        // Validation is positioned early to fail fast on invalid inputs (after error handling)
        // Auditing is positioned late to capture complete operation lifecycle including all decorator effects
        // RateLimiting is outermost to reject excessive requests as early as possible
        services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
        services.Decorate<IVacationService, ValidationVacationServiceDecorator>();
        services.Decorate<IVacationService, CircuitBreakerVacationServiceDecorator>();
        services.Decorate<IVacationService, RetryVacationServiceDecorator>();
        services.Decorate<IVacationService, CachingVacationServiceDecorator>();
        services.Decorate<IVacationService, MetricsVacationServiceDecorator>();
        services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
        services.Decorate<IVacationService, AuditingVacationServiceDecorator>();
        services.Decorate<IVacationService, RateLimitingVacationServiceDecorator>();

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            options.InstanceName = "VacationAPI_v2";
            options.ConfigurationOptions = new StackExchange.Redis.ConfigurationOptions
            {
                EndPoints = { options.Configuration },
                CommandMap = StackExchange.Redis.CommandMap.Create(new HashSet<string>
                {
                    "INFO", "CONFIG", "CLUSTER", "PING", "ECHO", "CLIENT"
                }, available: false),
                KeepAlive = 180,
                DefaultDatabase = 0,
                ConnectTimeout = 5000,
                SyncTimeout = 5000,
                AsyncTimeout = 5000,
                ConnectRetry = 3,
                ReconnectRetryPolicy = new StackExchange.Redis.ExponentialRetry(1000)
            };
        });

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
            builder.AddFilter("System.Net.Http", LogLevel.Warning);
        });

        // Register CQRS handlers with Scrutor auto-registration
        services.AddCqrsHandlers();

        // Register HATEOAS services
        services.AddHateoasServices();

        return services;
    }

    /// <summary>
    /// Registers HATEOAS hypermedia services for REST Level 3 API responses.
    /// </summary>
    /// <param name="services">Service collection to configure.</param>
    /// <returns>Configured service collection for method chaining.</returns>
    private static IServiceCollection AddHateoasServices(this IServiceCollection services)
    {
        // Required for LinkGenerator to work
        services.AddHttpContextAccessor();

        // Register link generator as singleton (thread-safe, stateless)
        services.AddSingleton<VacationLinkGenerator>();

        return services;
    }

    /// <summary>
    /// Registers all CQRS command and query handlers using Scrutor assembly scanning.
    /// Automatically discovers and registers all ICommandHandler and IQueryHandler implementations.
    /// </summary>
    /// <param name="services">Service collection to configure.</param>
    /// <returns>Configured service collection for method chaining.</returns>
    private static IServiceCollection AddCqrsHandlers(this IServiceCollection services)
    {
        // Auto-register all command handlers
        services.Scan(scan => scan
            .FromAssemblyOf<ICommand<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        // Auto-register all query handlers
        services.Scan(scan => scan
            .FromAssemblyOf<IQuery<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services;
    }

    /// <summary>
    /// Configures performance optimizations for HTTP clients and response compression.
    /// </summary>
    /// <param name="services">Service collection to configure.</param>
    /// <returns>Configured service collection for method chaining.</returns>
    public static IServiceCollection AddPerformanceOptimizations(this IServiceCollection services)
    {
        services.Configure<HostOptions>(options =>
        {
            options.ShutdownTimeout = TimeSpan.FromSeconds(30);
        });

        services.AddHttpClient("default", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        }).ConfigurePrimaryHttpMessageHandler(() =>
        {
            return new HttpClientHandler
            {
                MaxConnectionsPerServer = 50,
                UseCookies = false,
                UseDefaultCredentials = false
            };
        });

        services.AddResponseCompression();

        return services;
    }
}
