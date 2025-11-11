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
    new TestConfig("Single User", 1, 30),
    new TestConfig("Light Load", 3, 45),
    new TestConfig("Medium Load", 8, 60),
    new TestConfig("Heavy Load", 15, 60),
    new TestConfig("Stress Test", 25, 90)
};

WriteSection("🚀 BENCHMARK DEL PILOTO .NET DE VACACIONES");

Console.WriteLine("Verificando sistema...");
try
{
    var health = await TestApiHealth(baseUrl).ConfigureAwait(false);
    if (!health)
    {
        throw new InvalidOperationException("API no responde correctamente");
    }

    Success("Sistema OK");
}
catch (Exception ex)
{
    Failure($"Error: {ex.Message}");
    Environment.Exit(1);
}

Console.WriteLine("\nTest de respuesta individual...");
var singleTest = await TestSingleRequest(baseUrl, period, dept).ConfigureAwait(false);
if (singleTest.StatusCode == 200)
{
    Success($"Respuesta individual: {singleTest.ResponseTime} ms (HTTP {singleTest.StatusCode})");
}
else
{
    Failure($"Error en respuesta individual: HTTP {singleTest.StatusCode}");
}

var allResults = new List<BenchmarkResult>();
foreach (var testConfig in tests)
{
    var result = await StartLoadTest(testConfig, baseUrl, period, dept).ConfigureAwait(false);
    allResults.Add(result);

    if (result.Failed && result.SuccessRate < 10)
    {
        Failure("⚠️ Sistema saturado - deteniendo tests");
        break;
    }

    Console.WriteLine("\nPausa de recuperación...");
    await Task.Delay(15000).ConfigureAwait(false);
}

WriteSection("📊 RESUMEN FINAL");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"{"Test",-15} {"Users",-6} {"RPS",-8} {"Success",-8} {"Conflicts",-10} {"AvgResp(ms)",-12} Status");
Console.WriteLine(new string('-', 72));
Console.ResetColor();

foreach (var result in allResults)
{
    var status = result.Failed ? "FAIL" : "PASS";
    Console.ForegroundColor = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;
    Console.WriteLine($"{result.TestName,-15} {result.Users,-6} {result.RPS,-8} {result.SuccessRequests,-8} {result.ConflictRequests,-10} {result.AvgResponseTime,-12} {status}");
    Console.ResetColor();
}

var passedTests = allResults.Where(r => !r.Failed).ToList();
if (passedTests.Any())
{
    var maxUsers = passedTests.Max(r => r.Users);
    var maxRps = passedTests.Max(r => r.RPS);
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- LÍMITES DEL SISTEMA ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Máximo usuarios concurrentes: {maxUsers}");
    Console.WriteLine($"Máximo RPS sostenido: {maxRps}");
    Console.ResetColor();
}

var failedTests = allResults.Where(r => r.Failed).ToList();
if (failedTests.Any())
{
    var failPoint = failedTests.Min(r => r.Users);
    Failure($"Punto de falla: {failPoint} usuarios");
}

if (allResults.Any())
{
    var lastResult = allResults.Last();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- ANÁLISIS DE CUELLOS DE BOTELLA ---");
    Console.ResetColor();

    var bottlenecks = new List<string>();
    if (lastResult.MaxApiCpu > 70) bottlenecks.Add($"API CPU ({lastResult.MaxApiCpu:F1}%)");
    if (lastResult.MaxDbCpu > 70) bottlenecks.Add($"Database CPU ({lastResult.MaxDbCpu:F1}%)");
    if (lastResult.MaxApiMem > 70) bottlenecks.Add($"API Memory ({lastResult.MaxApiMem:F1}%)");
    if (lastResult.MaxDbMem > 70) bottlenecks.Add($"Database Memory ({lastResult.MaxDbMem:F1}%)");
    if (lastResult.AvgResponseTime > 1000) bottlenecks.Add($"Response Time ({lastResult.AvgResponseTime} ms)");

    if (bottlenecks.Any())
    {
        Failure($"Cuellos de botella detectados: {string.Join(", ", bottlenecks)}");
    }
    else
    {
        Success("No se detectaron cuellos de botella claros");
    }
}

Success("🎯 Benchmark completado. Datos disponibles para análisis de optimización.");

static async Task<ApiResponse> TestSingleRequest(string baseUrl, string period, string dept)
{
    var employeeId = Guid.NewGuid().ToString("N");
    var testDate = "2023-01-01";

    var body = new
    {
        periodIdHex = period,
        deptIdHex = dept,
        employeeIdHex = employeeId,
        day = testDate
    };

    return await ApiPost($"{baseUrl}/requests/day", body).ConfigureAwait(false);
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

static async Task ResetData()
{
    Console.WriteLine("\nReseteando datos...");
    try
    {
        var query = """
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

        await DockerHelpers.PostgreSqlQuery(query, "dotnet-postgres").ConfigureAwait(false);
        Success("Datos reseteados correctamente");
    }
    catch (Exception ex)
    {
        Failure($"Error al resetear datos: {ex.Message}");
    }
}

static async Task<BenchmarkResult> StartLoadTest(TestConfig testConfig, string baseUrl, string period, string dept)
{
    WriteSection(testConfig.Name);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Ejecutando: {testConfig.Users} usuarios por {testConfig.Duration} segundos");
    Console.ResetColor();

    await ResetData().ConfigureAwait(false);

    await Task.Delay(2000).ConfigureAwait(false);
    var baselineStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres").ConfigureAwait(false);
    baselineStats.Show("Baseline");

    double maxApiCpu = 0, maxApiMem = 0, maxDbCpu = 0, maxDbMem = 0;

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nIniciando carga...");
    Console.ResetColor();

    var startTime = DateTime.Now;
    var loadTasks = Enumerable.Range(1, testConfig.Users)
        .Select(userId => RunLoadJob(userId, testConfig.Duration, baseUrl, period, dept))
        .ToList();

    var monitorTask = Task.Run(async () =>
    {
        var endTime = startTime.AddSeconds(testConfig.Duration);

        while (DateTime.Now < endTime)
        {
            await Task.Delay(10000).ConfigureAwait(false);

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

            if (progress % 50 == 0)
            {
                currentStats.Show($"Current ({progress}%)");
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
    var successRate = totalRequests > 0 ? Math.Round((double)successfulRequests / totalRequests * 100, 2) : 0;
    var avgResponseTime = totalRequests > 0 ? Math.Round((double)totalResponseTime / totalRequests, 2) : 0;

    var finalStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres").ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Total Requests: {totalRequests}");
    Console.WriteLine($"HTTP 200 (Success): {successfulRequests}");
    Console.WriteLine($"HTTP 409 (Conflict): {conflictRequests}");
    Console.WriteLine($"HTTP Errors: {errorRequests}");
    Console.WriteLine($"Success Rate: {successRate}%");
    Console.WriteLine($"Requests/Second: {rps}");
    Console.WriteLine($"Avg Response Time: {avgResponseTime} ms");

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- PICOS DE RECURSOS ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Max API CPU: {maxApiCpu:F1}%");
    Console.WriteLine($"Max API Memory: {maxApiMem:F1}%");
    Console.WriteLine($"Max DB CPU: {maxDbCpu:F1}%");
    Console.WriteLine($"Max DB Memory: {maxDbMem:F1}%");
    Console.ResetColor();

    finalStats.Show("Final");

    var failed = successRate < 30 || avgResponseTime > 2000 || maxApiCpu > 85 || maxDbCpu > 85;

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

static async Task<LoadJobResult> RunLoadJob(int userId, int duration, string baseUrl, string period, string dept)
{
    var datePool = new[]
    {
        "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
        "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
    };

    var result = new LoadJobResult();
    var endTime = DateTime.Now.AddSeconds(duration);
    var random = new Random(userId);

    while (DateTime.Now < endTime)
    {
        try
        {
            var employeeId = Guid.NewGuid().ToString("N");
            var dateIndex = result.Requests % datePool.Length;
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

            if (response.StatusCode == 200) result.Successes++;
            else if (response.StatusCode == 409) result.Conflicts++;
            else result.Errors++;
        }
        catch
        {
            result.Requests++;
            result.Errors++;
        }

        await Task.Delay(random.Next(20, 100)).ConfigureAwait(false);
    }

    return result;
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
    double SuccessRate,
    double RPS,
    double AvgResponseTime,
    double MaxApiCpu,
    double MaxApiMem,
    double MaxDbCpu,
    double MaxDbMem,
    bool Failed);
