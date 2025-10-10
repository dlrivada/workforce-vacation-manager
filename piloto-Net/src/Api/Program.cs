using VacationApi.Configuration;
using VacationApi.Data;
using VacationApi.Endpoints;
using System.Security.Cryptography.X509Certificates;
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxConcurrentConnections = 2000;
    options.Limits.MaxConcurrentUpgradedConnections = 2000;
    options.Limits.MaxRequestBodySize = 1 * 1024 * 1024;
    options.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(120);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(5);
    options.Limits.Http2.MaxStreamsPerConnection = 100;
    options.Limits.Http2.InitialConnectionWindowSize = 1024 * 1024;
    options.Limits.Http2.InitialStreamWindowSize = 512 * 1024;
    options.Limits.Http3.MaxRequestHeaderFieldSize = 16 * 1024;
    options.Limits.MinRequestBodyDataRate = null;
    options.Limits.MinResponseDataRate = null;

    // EN: HTTP/3 requires HTTPS with TLS 1.3
    // EN: Using self-signed certificate for development/testing
    // ES: HTTP/3 requiere HTTPS con TLS 1.3
    // ES: Usando certificado auto-firmado para desarrollo/testing
    var certPath = Environment.GetEnvironmentVariable("ASPNETCORE_Kestrel__Certificates__Default__Path")
                   ?? "/https/aspnetapp.pfx";
    var certPassword = Environment.GetEnvironmentVariable("ASPNETCORE_Kestrel__Certificates__Default__Password")
                       ?? "YourSecurePassword123";

    X509Certificate2? certificate = null;
    if (File.Exists(certPath))
    {
        certificate = X509CertificateLoader.LoadPkcs12FromFile(certPath, certPassword);
    }

    // EN: Listen on port 5000 with HTTP/1.1, HTTP/2, and HTTP/3 support
    // ES: Escuchar en puerto 5000 con soporte HTTP/1.1, HTTP/2 y HTTP/3
    options.ListenAnyIP(5000, listenOptions =>
    {
        if (certificate != null)
        {
            // EN: HTTPS with HTTP/3, HTTP/2, and HTTP/1.1
            // ES: HTTPS con HTTP/3, HTTP/2 y HTTP/1.1
            listenOptions.UseHttps(certificate);
            listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2AndHttp3;
        }
        else
        {
            // EN: Fallback to HTTP/2 and HTTP/1.1 if no certificate available
            // ES: Fallback a HTTP/2 y HTTP/1.1 si no hay certificado disponible
            listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1AndHttp2;
        }
    });
});

var cpuCount = Environment.ProcessorCount;
var minThreads = cpuCount * 8;
var maxThreads = cpuCount * 32;
ThreadPool.SetMinThreads(minThreads, minThreads);
ThreadPool.SetMaxThreads(maxThreads, maxThreads);

builder.Services.AddVacationServices(builder.Configuration);
builder.Services.AddPerformanceOptimizations();
builder.Services.AddTelemetryServices();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Vacation API",
        Version = "v2.0",
        Description = "Vacation allocation API with HTTP/3 support"
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    options.SerializerOptions.WriteIndented = false;
});

var app = builder.Build();

// EN: Enable Swagger UI in all environments for API documentation
// ES: Habilitar Swagger UI en todos los entornos para documentación de API
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vacation API v2.0");
    c.RoutePrefix = "swagger";
    c.DocumentTitle = "Vacation API - Piloto-Net (.NET 9)";
});

// EN: Serve the existing OpenAPI specification at /api-docs/json
// ES: Servir la especificación OpenAPI existente en /api-docs/json
app.MapGet("/api-docs/json", () =>
{
    // In Docker: /api-specification.json, In dev: ../../api-specification.json
    var specPath = "/api-specification.json";
    if (!File.Exists(specPath))
    {
        // Fallback to project root if running from development
        specPath = Path.Combine(Directory.GetCurrentDirectory(), "../../api-specification.json");
    }
    var jsonContent = File.ReadAllText(specPath);
    return Results.Content(jsonContent, "application/json");
});

app.UseResponseCompression();

// prometheus-net will provide both HTTP/Kestrel metrics (via UseHttpMetrics)
// and .NET runtime/GC metrics (via DotNetRuntimeStatsBuilder)
// No need for UseOpenTelemetryPrometheusScrapingEndpoint - use MapMetrics() instead

// Map prometheus-net metrics endpoint (will merge with OpenTelemetry metrics)
app.UseHttpMetrics();  // Capture HTTP metrics with prometheus-net

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    await next();
});

using (var scope = app.Services.CreateScope())
{
    var dbInitializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await dbInitializer.InitializeAsync();
}

app.MapHealthEndpoints();
app.MapVacationEndpoints();
app.MapAdminEndpoints();
app.MapAdminHREndpoints();
app.MapMetrics();  // Map prometheus-net metrics to /metrics endpoint

app.Lifetime.ApplicationStarted.Register(() =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Vacation API started successfully");
    logger.LogInformation("Processor count: {ProcessorCount}", Environment.ProcessorCount);
    logger.LogInformation("Working set: {WorkingSet:N0} bytes", Environment.WorkingSet);

    // Log ThreadPool configuration (parallelism markers)
    ThreadPool.GetMinThreads(out var minWorker, out var minIo);
    ThreadPool.GetMaxThreads(out var maxWorker, out var maxIo);
    logger.LogInformation("ThreadPool Min (Worker/IO): {MinWorker}/{MinIO}", minWorker, minIo);
    logger.LogInformation("ThreadPool Max (Worker/IO): {MaxWorker}/{MaxIO}", maxWorker, maxIo);

    // EN: Log HTTP protocol support
    // ES: Registrar soporte de protocolo HTTP
    var certExists = File.Exists(Environment.GetEnvironmentVariable("ASPNETCORE_Kestrel__Certificates__Default__Path")
                                 ?? "/https/aspnetapp.pfx");
    if (certExists)
    {
        logger.LogInformation("HTTP/3 (QUIC) enabled on port 5000");
        logger.LogInformation("HTTP/2 enabled on port 5000");
        logger.LogInformation("HTTP/1.1 enabled on port 5000");
    }
    else
    {
        logger.LogWarning("HTTP/3 disabled - certificate not found. Using HTTP/2 and HTTP/1.1");
    }
});

app.Lifetime.ApplicationStopping.Register(() =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Application is shutting down gracefully...");
});

await app.RunAsync();

public partial class Program { }
