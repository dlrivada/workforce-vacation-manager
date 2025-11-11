#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static PilotScripts.Shared.ScriptGlobals;

var baseUrl = "https://localhost:5000";
var period = "11111111111111111111111111111111";
var dept = "22222222222222222222222222222222";

var tests = new[]
{
    new TestConfig("Warm Up", 2, 15),
    new TestConfig("Single User Optimized", 1, 30),
    new TestConfig("Multi Core Test", 8, 30),
    new TestConfig("High Concurrency", 16, 30),
    new TestConfig("Stress Test", 32, 45)
};

WriteSection("🚀 BENCHMARK .NET OPTIMIZADO PARA MÚLTIPLES NÚCLEOS");

Console.WriteLine("Verificando sistema optimizado...");
try
{
    var health = await TestApiHealth(baseUrl).ConfigureAwait(false);
    if (!health)
    {
        throw new InvalidOperationException("API no responde correctamente");
    }

    Success("API .NET optimizada funcionando");
}
catch (Exception ex)
{
    Failure($"Error: {ex.Message}");
    Environment.Exit(1);
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\nVerificando configuración de hardware...");
Console.ResetColor();

var cores = Environment.ProcessorCount;
var memoryGb = Math.Round(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024.0 * 1024 * 1024), 1);

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine($"💻 Núcleos lógicos disponibles: {cores}");
Console.WriteLine($"💾 Memoria total: {memoryGb} GB");
Console.ResetColor();

if (cores >= 16)
{
    Success("🚀 Sistema de alto rendimiento detectado");
}
else if (cores >= 8)
{
    Success("⚡ Sistema multi-núcleo detectado");
}
else
{
    Warning("⚠️ Sistema con núcleos limitados");
}

var optimizedResults = new List<BenchmarkResult>();
foreach (var testConfig in tests)
{
    var result = await StartLoadTest(testConfig, baseUrl, period, dept).ConfigureAwait(false);
    if (result is not null)
    {
        optimizedResults.Add(result);

        if (result.ValidResponseRate < 50 && result.ErrorRequests > result.TotalRequests * 0.3)
        {
            Failure("⚠️ Sistema saturado - evaluando si continuar...");
            if (testConfig.Users >= 16)
            {
                Failure("🛑 Deteniendo en carga alta debido a errores excesivos");
                break;
            }
        }

        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("\nPausa de recuperación...");
        Console.ResetColor();
        await Task.Delay(5000).ConfigureAwait(false);
    }
}

WriteSection("📊 RESUMEN FINAL OPTIMIZADO");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"{"Test",-20} {"Users",-6} {"RPS",-8} {"Success",-8} {"Conflicts",-10} {"Valid%",-12} {"AvgResp(ms)",-12} Status");
Console.WriteLine(new string('-', 92));
Console.ResetColor();

foreach (var result in optimizedResults)
{
    Console.ForegroundColor = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;
    Console.WriteLine(
        $"{result.TestName,-20} {result.Users,-6} {result.RPS,-8} {result.SuccessRequests,-8} {result.ConflictRequests,-10} {result.ValidResponseRate + "%",-12} {result.AvgResponseTime,-12} {(result.Failed ? "FAIL" : "PASS")}");
    Console.ResetColor();
}

var bestResults = optimizedResults.Where(r => r.ValidResponseRate > 80).ToList();
if (bestResults.Any())
{
    var maxRps = bestResults.Max(r => r.RPS);
    var maxUsers = bestResults.Max(r => r.Users);
    var avgResponseTime = bestResults.Average(r => r.AvgResponseTime);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RENDIMIENTO ÓPTIMO ALCANZADO ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"💫 Máximo RPS sostenido: {maxRps}");
    Console.WriteLine($"👥 Máximo usuarios concurrentes: {maxUsers}");
    Console.WriteLine($"⚡ Tiempo de respuesta promedio: {Math.Round(avgResponseTime, 2)} ms");
    Console.WriteLine($"🔥 Eficiencia por núcleo: {Math.Round(maxRps / cores, 2)} RPS/núcleo");
    Console.ResetColor();
}

if (optimizedResults.Any())
{
    var maxCpuUsage = optimizedResults.Max(r => r.MaxApiCpu);
    var maxMemUsage = optimizedResults.Max(r => r.MaxApiMem);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- UTILIZACIÓN DE HARDWARE ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"🖥️ Pico de CPU API: {Math.Round(maxCpuUsage, 1)}%");
    Console.WriteLine($"💾 Pico de Memoria API: {Math.Round(maxMemUsage, 1)}%");
    Console.ResetColor();

    if (maxCpuUsage < 50)
    {
        Warning("💡 CPU subutilizada - hay margen para mayor concurrencia");
    }
    else if (maxCpuUsage > 300)
    {
        Success("🚀 Excelente paralelización - aprovechando múltiples núcleos");
    }
    else
    {
        Success("⚡ Utilización CPU eficiente");
    }
}

Success("🎯 Benchmark optimizado completado con configuraciones de alto rendimiento!");
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📈 Configuraciones aplicadas:");
Console.ForegroundColor = ConsoleColor.Gray;
Console.WriteLine("   • Connection pooling: Max 200 conexiones");
Console.WriteLine("   • Kestrel: Hasta 1000 conexiones concurrentes");
Console.WriteLine($"   • ThreadPool optimizado para {cores} núcleos");
Console.WriteLine("   • PostgreSQL optimizado para I/O paralelo");
Console.ResetColor();

static async Task<int> ResetAllSlots()
{
    Warning("Reseteando TODOS los slots disponibles...");

    try
    {
        var resetQuery = """
        UPDATE day_slots SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

        await DockerHelpers.PostgreSqlQuery(resetQuery, "dotnet-postgres").ConfigureAwait(false);

        var countQuery = "SELECT COUNT(*) FROM day_slots WHERE status='AVAILABLE';";
        var availableStr = await DockerHelpers.PostgreSqlQuery(countQuery, "dotnet-postgres").ConfigureAwait(false);
        var available = int.Parse(availableStr.Trim(), System.Globalization.CultureInfo.InvariantCulture);

        Success($"{available} slots disponibles");
        return available;
    }
    catch (Exception ex)
    {
        Failure($"Error al resetear: {ex.Message}");
        return 0;
    }
}

static async Task<BenchmarkResult?> StartLoadTest(TestConfig testConfig, string baseUrl, string period, string dept)
{
    WriteSection(testConfig.Name);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Ejecutando: {testConfig.Users} usuarios por {testConfig.Duration} segundos");
    Console.ResetColor();

    var availableSlots = await ResetAllSlots().ConfigureAwait(false);
    if (availableSlots < 10)
    {
        Failure($"No hay suficientes slots disponibles ({availableSlots})");
        return null;
    }

    await Task.Delay(2000).ConfigureAwait(false);
    var baselineStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres").ConfigureAwait(false);
    baselineStats.Show("Baseline");

    double maxApiCpu = 0, maxApiMem = 0, maxDbCpu = 0, maxDbMem = 0;

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nIniciando carga optimizada...");
    Console.ResetColor();

    var startTime = DateTime.Now;
    var loadTasks = Enumerable.Range(1, testConfig.Users)
        .Select(userId => RunOptimizedLoadJob(userId, testConfig.Duration, userId, baseUrl, period, dept))
        .ToList();

    var monitorTask = Task.Run(async () =>
    {
        var endTime = startTime.AddSeconds(testConfig.Duration);

        while (DateTime.Now < endTime)
        {
            await Task.Delay(5000).ConfigureAwait(false);

            var elapsed = (DateTime.Now - startTime).TotalSeconds;
            var progress = Math.Min(100, Math.Round((elapsed / testConfig.Duration) * 100));
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"  Progreso: {progress}% ({Math.Round(elapsed)}s)");
            Console.ResetColor();

            var currentStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres").ConfigureAwait(false);
            maxApiCpu = Math.Max(maxApiCpu, currentStats.ApiCpu);
            maxApiMem = Math.Max(maxApiMem, currentStats.ApiMem);
            maxDbCpu = Math.Max(maxDbCpu, currentStats.DbCpu);
            maxDbMem = Math.Max(maxDbMem, currentStats.DbMem);

            if (progress == 50)
            {
                currentStats.Show("Mid-Test (50%)");
            }
        }
    });

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nFinalizando...");
    Console.ResetColor();

    var results = await Task.WhenAll(loadTasks).ConfigureAwait(false);
    await monitorTask.ConfigureAwait(false);

    var totalRequests = results.Sum(r => r.Requests);
    var successfulRequests = results.Sum(r => r.Successes);
    var conflictRequests = results.Sum(r => r.Conflicts);
    var errorRequests = results.Sum(r => r.Errors);
    var totalResponseTime = results.Sum(r => r.TotalResponseTime);

    var rps = Math.Round((double)totalRequests / testConfig.Duration, 2);
    var validResponses = successfulRequests + conflictRequests;
    var successRate = totalRequests > 0 ? Math.Round((double)validResponses / totalRequests * 100, 2) : 0;
    var avgResponseTime = totalRequests > 0 ? Math.Round((double)totalResponseTime / totalRequests, 2) : 0;

    var finalStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres").ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS OPTIMIZADOS ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Total Requests: {totalRequests}");
    Console.WriteLine($"HTTP 200 (Success): {successfulRequests}");
    Console.WriteLine($"HTTP 409 (Valid Conflict): {conflictRequests}");
    Console.WriteLine($"HTTP Errors: {errorRequests}");
    Console.WriteLine($"Valid Response Rate: {successRate}%");
    Console.WriteLine($"Requests/Second: {rps}");
    Console.WriteLine($"Avg Response Time: {avgResponseTime} ms");

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- UTILIZACIÓN DE RECURSOS ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Max API CPU: {Math.Round(maxApiCpu, 1)}%");
    Console.WriteLine($"Max API Memory: {Math.Round(maxApiMem, 1)}%");
    Console.WriteLine($"Max DB CPU: {Math.Round(maxDbCpu, 1)}%");
    Console.WriteLine($"Max DB Memory: {Math.Round(maxDbMem, 1)}%");
    Console.ResetColor();

    finalStats.Show("Final");

    var failed = successRate < 80 || avgResponseTime > 1000 || errorRequests > totalRequests * 0.1;

    return new BenchmarkResult(
        testConfig.Name,
        testConfig.Users,
        testConfig.Duration,
        totalRequests,
        successfulRequests,
        conflictRequests,
        errorRequests,
        successRate,
        rps,
        avgResponseTime,
        maxApiCpu,
        maxApiMem,
        maxDbCpu,
        maxDbMem,
        failed);
}

static async Task<LoadJobResult> RunOptimizedLoadJob(int userId, int duration, int userOffset, string baseUrl, string period, string dept)
{
    var datePool = new[]
    {
        "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
        "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
    };

    var result = new LoadJobResult();
    var random = new Random(userId);

    await Task.Delay(userOffset * 50).ConfigureAwait(false);

    var endTime = DateTime.Now.AddSeconds(duration);

    while (DateTime.Now < endTime)
    {
        try
        {
            var employeeId = Guid.NewGuid().ToString("N");
            var dateIndex = (result.Requests + userOffset) % datePool.Length;
            var testDate = datePool[dateIndex];

            var body = new
            {
                periodIdHex = period,
                deptIdHex = dept,
                employeeIdHex = employeeId,
                day = testDate
            };

            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{baseUrl}/requests/day", body).ConfigureAwait(false);
            sw.Stop();

            result.Requests++;
            result.TotalResponseTime += sw.ElapsedMilliseconds;

            if (response.StatusCode == 200)
            {
                result.Successes++;
            }
            else if (response.StatusCode == 409)
            {
                result.Conflicts++;
            }
            else
            {
                result.Errors++;
            }
        }
        catch (Exception ex)
        {
            result.Requests++;
            if (ex.Message.Contains("409", StringComparison.Ordinal))
            {
                result.Conflicts++;
            }
            else
            {
                result.Errors++;
            }
        }

        await Task.Delay(random.Next(10, 50)).ConfigureAwait(false);
    }

    return result;
}

static void WriteSection(string title)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($" {title} ");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ResetColor();
}

static void Success(string message)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"✅ {message}");
    Console.ResetColor();
}

static void Failure(string message)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ {message}");
    Console.ResetColor();
}

static void Warning(string message)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(message);
    Console.ResetColor();
}

internal sealed record TestConfig(string Name, int Users, int Duration);

internal sealed record LoadJobResult
{
    public int Requests { get; set; }
    public int Successes { get; set; }
    public int Conflicts { get; set; }
    public int Errors { get; set; }
    public long TotalResponseTime { get; set; }
}

internal sealed record BenchmarkResult(
    string TestName,
    int Users,
    int Duration,
    int TotalRequests,
    int SuccessRequests,
    int ConflictRequests,
    int ErrorRequests,
    double ValidResponseRate,
    double RPS,
    double AvgResponseTime,
    double MaxApiCpu,
    double MaxApiMem,
    double MaxDbCpu,
    double MaxDbMem,
    bool Failed);
