using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Prometheus;
using Prometheus.DotNetRuntime;

namespace VacationApi.Configuration;

public static class TelemetryConfiguration
{
    private static IDisposable? _dotnetRuntimeStats;
    private static readonly object _lock = new object();
    private static bool _isInitialized = false;

    public static IServiceCollection AddTelemetryServices(this IServiceCollection services)
    {
        // Configure prometheus-net for .NET runtime metrics (GC, memory, threads, etc)
        // This provides much better GC metrics than OpenTelemetry Runtime instrumentation
        // Only initialize once to avoid errors in tests
        lock (_lock)
        {
            if (!_isInitialized)
            {
                try
                {
                    _dotnetRuntimeStats = DotNetRuntimeStatsBuilder
                        .Customize()
                        .WithGcStats()           // GC metrics (collections, heap size, etc)
                        .WithThreadPoolStats()   // ThreadPool metrics
                        .WithContentionStats()   // Lock contention metrics
                        .WithJitStats()          // JIT compilation metrics
                        .WithExceptionStats()    // Exception metrics
                        .StartCollecting();
                    _isInitialized = true;
                }
                catch (InvalidOperationException)
                {
                    // Already initialized by another instance, ignore
                    _isInitialized = true;
                }
            }
        }

        // Keep OpenTelemetry for tracing only (not metrics)
        // prometheus-net will handle all metrics collection
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddAttributes(new Dictionary<string, object>
                {
                    ["pilot"] = "dotnet",
                    ["tech"] = "net9-postgres"
                }))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                {
                    // Configurar instrumentación ASP.NET Core
                    options.RecordException = true;
                    options.Filter = (httpContext) =>
                    {
                        // Filtrar health checks para reducir ruido
                        return !httpContext.Request.Path.Value?.Contains("/health") == true;
                    };
                })
                .AddHttpClientInstrumentation(options =>
                {
                    // Configurar instrumentación HTTP Client
                    options.RecordException = true;
                })
                .AddSource("VacationApi")); // Source personalizado para nuestras métricas

        return services;
    }
}
