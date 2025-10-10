using Microsoft.Extensions.Caching.Distributed;
using VacationApi.Data;
using VacationApi.Services;

namespace VacationApi.Configuration;

public static class ServiceConfiguration
{
    public static IServiceCollection AddVacationServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQL") ??
            "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

        services.AddSingleton<DatabaseInitializer>(provider =>
            new DatabaseInitializer(connectionString, provider.GetRequiredService<ILogger<DatabaseInitializer>>()));

        services.AddScoped<VacationService>(provider =>
            new VacationService(
                connectionString,
                provider.GetRequiredService<IDistributedCache>(),
                provider.GetRequiredService<ILogger<VacationService>>()));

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

        return services;
    }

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
