#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using System.Diagnostics;
using System.Text.RegularExpressions;
using PilotNodeScripts.Shared;
using static PilotNodeScripts.Shared.ScriptGlobals;

const string BaseUrl = "http://localhost:3000";
const string PeriodIdHex = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";
const string DeptIdHex = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";

var tests = new[]
{
    new LoadTestConfig("Warm Up", users: 2, durationSeconds: 15),
    new LoadTestConfig("Single User Optimized", users: 1, durationSeconds: 30),
    new LoadTestConfig("Multi Core Test", users: 8, durationSeconds: 30),
    new LoadTestConfig("High Concurrency", users: 16, durationSeconds: 30),
    new LoadTestConfig("Stress Test", users: 32, durationSeconds: 45)
};

var datePool = new[]
{
    "2025-10-15",
    "2025-10-16",
    "2025-10-17",
    "2025-10-18",
    "2025-10-19",
    "2025-10-20",
    "2025-10-21",
    "2025-10-22",
    "2025-10-23",
    "2025-10-24"
};

WriteSection("🚀 BENCHMARK NODE.JS OPTIMIZADO - COMPARACIÓN CON .NET");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("Verificando sistema optimizado...");
Console.ResetColor();

if (!await TestApiHealth(BaseUrl).ConfigureAwait(false))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ API no responde correctamente - verifica que el piloto Node.js esté levantado");
    Console.ResetColor();
    return 1;
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("✅ API Node.js optimizada funcionando");
Console.ResetColor();

var hardware = PrintHardwareSnapshot();

var allResults = new List<LoadTestResult>();

foreach (var test in tests)
{
    var result = await RunLoadTestAsync(test, datePool).ConfigureAwait(false);
    if (result is null)
    {
        continue;
    }

    allResults.Add(result);

    if (ShouldStopEarly(test, result))
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\n🛑 Deteniendo pruebas debido a errores excesivos en cargas altas");
        Console.ResetColor();
        break;
    }

    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("\nPausa de recuperación...");
    Console.ResetColor();
    await Task.Delay(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
}

PrintFinalSummary(allResults, hardware);

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("🎯 Benchmark Node.js optimizado completado!");
Console.ResetColor();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📈 Configuraciones aplicadas:");
Console.ResetColor();
Console.ForegroundColor = ConsoleColor.DarkGray;
Console.WriteLine("   • Connection pooling TypeORM: Min 10, Max 200 conexiones");
Console.WriteLine("   • Express optimizado: CORS, JSON parsing, compression");
Console.WriteLine("   • Clustering: Múltiples workers en producción");
Console.WriteLine("   • MySQL optimizado: Mismas configuraciones que .NET");
Console.WriteLine("   • UV_THREADPOOL_SIZE: 32 threads para I/O");
Console.ResetColor();

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Para comparar con .NET, ejecutar: ..\\piloto-Net\\scripts\\benchmark-optimized.ps1");
Console.ResetColor();

return 0;

static void WriteSection(string title)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine();
    Console.WriteLine(new string('=', 60));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($" {title} ");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ResetColor();
}

static async Task<LoadTestResult?> RunLoadTestAsync(LoadTestConfig config, IReadOnlyList<string> datePool)
{
    WriteSection(config.Name);

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Ejecutando: {config.Users} usuarios por {config.DurationSeconds} segundos");
    Console.ResetColor();

    var availableSlots = await ResetAllSlotsAsync().ConfigureAwait(false);
    if (availableSlots < 10)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"❌ No hay suficientes slots disponibles ({availableSlots})");
        Console.ResetColor();
        return null;
    }

    await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);

    var tracker = new ResourceTracker();
    var baseline = await ResourceStats.GetStats().ConfigureAwait(false);
    tracker.Update(baseline);
    baseline.Show("Baseline");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nIniciando carga optimizada Node.js...");
    Console.ResetColor();

    var endTime = DateTime.UtcNow.AddSeconds(config.DurationSeconds);
    var stopwatch = Stopwatch.StartNew();

    var workerTasks = Enumerable.Range(0, config.Users)
        .Select(index => RunWorkerAsync(index, endTime, datePool))
        .ToList();

    using var monitorCts = new CancellationTokenSource();
    var monitorTask = MonitorProgressAsync(stopwatch, TimeSpan.FromSeconds(config.DurationSeconds), tracker, monitorCts.Token);

    var workerResults = await Task.WhenAll(workerTasks).ConfigureAwait(false);
    stopwatch.Stop();

    monitorCts.Cancel();
    try
    {
        await monitorTask.ConfigureAwait(false);
    }
    catch (TaskCanceledException)
    {
        // Expected when monitor is cancelled.
    }

    var aggregated = AggregateWorkerResults(workerResults);

    var finalStats = await ResourceStats.GetStats().ConfigureAwait(false);
    tracker.Update(finalStats);

    var result = new LoadTestResult
    {
        TestName = config.Name,
        Users = config.Users,
        DurationSeconds = config.DurationSeconds,
        TotalRequests = aggregated.TotalRequests,
        SuccessRequests = aggregated.SuccessRequests,
        ConflictRequests = aggregated.ConflictRequests,
        ErrorRequests = aggregated.ErrorRequests,
        RequestsPerSecond = aggregated.TotalRequests > 0
            ? Math.Round(aggregated.TotalRequests / (double)config.DurationSeconds, 2)
            : 0,
        ValidResponseRate = aggregated.TotalRequests > 0
            ? Math.Round((aggregated.SuccessRequests + aggregated.ConflictRequests) / (double)aggregated.TotalRequests * 100, 2)
            : 0,
        AverageResponseTime = aggregated.TotalRequests > 0
            ? Math.Round(aggregated.TotalResponseTime / (double)aggregated.TotalRequests, 2)
            : 0,
        MaxApiCpu = tracker.MaxApiCpu,
        MaxApiMem = tracker.MaxApiMem,
        MaxDbCpu = tracker.MaxDbCpu,
        MaxDbMem = tracker.MaxDbMem
    };

    result.Failed = result.ValidResponseRate < 80
                    || result.AverageResponseTime > 1000
                    || result.ErrorRequests > result.TotalRequests * 0.1;

    PrintTestResults(result, tracker);

    finalStats.Show("Final");

    return result;
}

static async Task<int> ResetAllSlotsAsync()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Reseteando TODOS los slots disponibles...");
    Console.ResetColor();

    const string resetSql = """
UPDATE day_slots
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;
""";

    const string countSql = """
SELECT COUNT(*)
FROM day_slots
WHERE status = 'AVAILABLE'
  AND period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA');
""";

    try
    {
        await DockerHelpers.MySqlQuery(resetSql).ConfigureAwait(false);
        var countOutput = await DockerHelpers.MySqlQuery(countSql).ConfigureAwait(false);
        var available = ParseFirstInteger(countOutput);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✅ {available} slots disponibles");
        Console.ResetColor();

        return available;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"❌ Error al resetear: {ex.Message}");
        Console.ResetColor();
        return 0;
    }
}

static int ParseFirstInteger(string input)
{
    var match = Regex.Match(input, "\\d+");
    return match.Success ? int.Parse(match.Value, System.Globalization.CultureInfo.InvariantCulture) : 0;
}

static async Task MonitorProgressAsync(Stopwatch stopwatch, TimeSpan duration, ResourceTracker tracker, CancellationToken cancellationToken)
{
    var midpointLogged = false;

    while (stopwatch.Elapsed < duration)
    {
        var remaining = duration - stopwatch.Elapsed;
        var delay = remaining > TimeSpan.FromSeconds(5) ? TimeSpan.FromSeconds(5) : remaining;
        if (delay > TimeSpan.Zero)
        {
            try
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        var elapsedSeconds = Math.Round(stopwatch.Elapsed.TotalSeconds);
        var progress = Math.Min(100, Math.Round(stopwatch.Elapsed.TotalSeconds / Math.Max(1, duration.TotalSeconds) * 100));

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  Progreso: {progress}% ({elapsedSeconds}s)");
        Console.ResetColor();

        var stats = await ResourceStats.GetStats().ConfigureAwait(false);
        tracker.Update(stats);

        if (!midpointLogged && progress >= 50)
        {
            stats.Show("Mid-Test (50%)");
            midpointLogged = true;
        }
    }
}

static AggregatedCounters AggregateWorkerResults(IEnumerable<WorkerResult> results)
{
    var aggregate = new AggregatedCounters();

    foreach (var result in results)
    {
        aggregate.TotalRequests += result.TotalRequests;
        aggregate.SuccessRequests += result.SuccessRequests;
        aggregate.ConflictRequests += result.ConflictRequests;
        aggregate.ErrorRequests += result.ErrorRequests;
        aggregate.TotalResponseTime += result.TotalResponseTime;
    }

    return aggregate;
}

static async Task<WorkerResult> RunWorkerAsync(int workerIndex, DateTime endTime, IReadOnlyList<string> datePool)
{
    var stats = new WorkerResult();
    var offset = workerIndex + 1;

    try
    {
        await Task.Delay(TimeSpan.FromMilliseconds(offset * 50)).ConfigureAwait(false);
    }
    catch (TaskCanceledException)
    {
        return stats;
    }

    while (DateTime.UtcNow < endTime)
    {
        var requestIndex = (stats.TotalRequests + offset) % datePool.Count;
        var body = new
        {
            periodIdHex = PeriodIdHex,
            deptIdHex = DeptIdHex,
            employeeIdHex = NewEmployeeHex(),
            day = datePool[requestIndex]
        };

        ApiResponse response;
        try
        {
            response = await ApiPost($"{BaseUrl}/requests/day", body).ConfigureAwait(false);
        }
        catch
        {
            response = new ApiResponse
            {
                StatusCode = 0,
                ResponseTime = 0
            };
        }

        stats.TotalRequests++;
        if (response.ResponseTime > 0)
        {
            stats.TotalResponseTime += response.ResponseTime;
        }

        switch (response.StatusCode)
        {
            case 200:
                stats.SuccessRequests++;
                break;
            case 409:
                stats.ConflictRequests++;
                break;
            default:
                stats.ErrorRequests++;
                break;
        }

        var remaining = endTime - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            break;
        }

        var delay = Math.Min(Random.Shared.Next(10, 51), (int)remaining.TotalMilliseconds);
        if (delay > 0)
        {
            try
            {
                await Task.Delay(delay).ConfigureAwait(false);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    return stats;
}

static void PrintTestResults(LoadTestResult result, ResourceTracker tracker)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS OPTIMIZADOS NODE.JS ---");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Total Requests: {result.TotalRequests}");
    Console.WriteLine($"HTTP 200 (Success): {result.SuccessRequests}");
    Console.WriteLine($"HTTP 409 (Valid Conflict): {result.ConflictRequests}");
    Console.WriteLine($"HTTP Errors: {result.ErrorRequests}");
    Console.WriteLine($"Valid Response Rate: {result.ValidResponseRate:F2}%");
    Console.WriteLine($"Requests/Second: {result.RequestsPerSecond:F2}");
    Console.WriteLine($"Avg Response Time: {result.AverageResponseTime:F2} ms");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- UTILIZACIÓN DE RECURSOS ---");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Max API CPU: {tracker.MaxApiCpu:F1}%");
    Console.WriteLine($"Max API Memory: {tracker.MaxApiMem:F1}%");
    Console.WriteLine($"Max DB CPU: {tracker.MaxDbCpu:F1}%");
    Console.WriteLine($"Max DB Memory: {tracker.MaxDbMem:F1}%");
    Console.ResetColor();
}

static bool ShouldStopEarly(LoadTestConfig config, LoadTestResult result)
    => result.ValidResponseRate < 50
       && result.ErrorRequests > result.TotalRequests * 0.3
       && config.Users >= 16;

static HardwareSnapshot PrintHardwareSnapshot()
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("Verificando configuración de hardware...");
    Console.ResetColor();

    var snapshot = HardwareSnapshot.Capture();

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"💻 Núcleos lógicos disponibles: {snapshot.LogicalCores}");
    Console.ResetColor();

    if (snapshot.TotalMemoryGb.HasValue)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"💾 Memoria total: {snapshot.TotalMemoryGb:F1} GB");
        Console.ResetColor();
    }

    if (snapshot.LogicalCores >= 16)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("🚀 Sistema de alto rendimiento detectado");
    }
    else if (snapshot.LogicalCores >= 8)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("⚡ Sistema multi-núcleo detectado");
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("⚠️ Sistema con núcleos limitados");
    }

    Console.ResetColor();
    return snapshot;
}

static void PrintFinalSummary(IReadOnlyList<LoadTestResult> results, HardwareSnapshot hardware)
{
    WriteSection("📊 RESUMEN FINAL NODE.JS OPTIMIZADO");

    if (results.Count == 0)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("No se ejecutaron pruebas de benchmark.");
        Console.ResetColor();
        return;
    }

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"{FormatColumn("Test", 20)} {FormatColumn("Users", 6)} {FormatColumn("RPS", 8)} {FormatColumn("Success", 8)} {FormatColumn("Conflicts", 10)} {FormatColumn("Valid%", 12)} {FormatColumn("AvgResp(ms)", 12)} Status");
    Console.WriteLine(new string('-', 90));
    Console.ResetColor();

    foreach (var result in results)
    {
        var status = result.Failed ? "FAIL" : "PASS";
        var color = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;

        Console.ForegroundColor = color;
        Console.WriteLine($"{FormatColumn(result.TestName, 20)} {FormatColumn(result.Users.ToString(), 6)} {FormatColumn(result.RequestsPerSecond.ToString("F2"), 8)} {FormatColumn(result.SuccessRequests.ToString(), 8)} {FormatColumn(result.ConflictRequests.ToString(), 10)} {FormatColumn($"{result.ValidResponseRate:F2}%", 12)} {FormatColumn(result.AverageResponseTime.ToString("F2"), 12)} {status}");
        Console.ResetColor();
    }

    var bestResults = results.Where(r => r.ValidResponseRate > 80).ToList();
    if (bestResults.Count > 0)
    {
        var maxRps = bestResults.Max(r => r.RequestsPerSecond);
        var maxUsers = bestResults.Max(r => r.Users);
        var avgResponse = bestResults.Average(r => r.AverageResponseTime);

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("--- RENDIMIENTO ÓPTIMO ALCANZADO ---");
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"💫 Máximo RPS sostenido: {maxRps:F2}");
        Console.WriteLine($"👥 Máximo usuarios concurrentes: {maxUsers}");
        Console.WriteLine($"⚡ Tiempo de respuesta promedio: {avgResponse:F2} ms");

        var efficiency = Math.Round(maxRps / Math.Max(1, hardware.LogicalCores), 2);
        Console.WriteLine($"🔥 Eficiencia por núcleo: {efficiency} RPS/núcleo");
        Console.ResetColor();
    }

    if (results.Count > 0)
    {
        var maxCpuUsage = results.Max(r => r.MaxApiCpu);
        var maxMemUsage = results.Max(r => r.MaxApiMem);

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("--- UTILIZACIÓN DE HARDWARE NODE.JS ---");
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"🖥️ Pico de CPU API: {maxCpuUsage:F1}%");
        Console.WriteLine($"💾 Pico de Memoria API: {maxMemUsage:F1}%");
        Console.ResetColor();

        if (maxCpuUsage < 100)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("💡 Node.js limitado por Event Loop - no puede usar todos los núcleos eficientemente");
        }
        else if (maxCpuUsage > 200)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("⚡ Clustering funcionando - usando múltiples procesos");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("📊 Utilización CPU típica de Node.js");
        }

        Console.ResetColor();
    }
}

static string FormatColumn(string value, int width)
{
    var text = value ?? string.Empty;
    if (text.Length > width)
    {
        var sliceLength = Math.Max(0, width - 3);
        var prefix = sliceLength > 0 ? text[..sliceLength] : string.Empty;
        return prefix + "...";
    }

    return text.PadRight(width);
}

private sealed record LoadTestConfig(string Name, int Users, int DurationSeconds);

private sealed class WorkerResult
{
    public int TotalRequests { get; set; }
    public int SuccessRequests { get; set; }
    public int ConflictRequests { get; set; }
    public int ErrorRequests { get; set; }
    public long TotalResponseTime { get; set; }
}

private sealed class AggregatedCounters
{
    public int TotalRequests { get; set; }
    public int SuccessRequests { get; set; }
    public int ConflictRequests { get; set; }
    public int ErrorRequests { get; set; }
    public long TotalResponseTime { get; set; }
}

private sealed class LoadTestResult
{
    public string TestName { get; set; } = string.Empty;
    public int Users { get; set; }
    public int DurationSeconds { get; set; }
    public int TotalRequests { get; set; }
    public int SuccessRequests { get; set; }
    public int ConflictRequests { get; set; }
    public int ErrorRequests { get; set; }
    public double ValidResponseRate { get; set; }
    public double RequestsPerSecond { get; set; }
    public double AverageResponseTime { get; set; }
    public double MaxApiCpu { get; set; }
    public double MaxApiMem { get; set; }
    public double MaxDbCpu { get; set; }
    public double MaxDbMem { get; set; }
    public bool Failed { get; set; }
}

private sealed class ResourceTracker
{
    private readonly object _sync = new();

    public double MaxApiCpu { get; private set; }
    public double MaxApiMem { get; private set; }
    public double MaxDbCpu { get; private set; }
    public double MaxDbMem { get; private set; }

    public void Update(ResourceStats stats)
    {
        lock (_sync)
        {
            MaxApiCpu = Math.Max(MaxApiCpu, stats.ApiCpu);
            MaxApiMem = Math.Max(MaxApiMem, stats.ApiMem);
            MaxDbCpu = Math.Max(MaxDbCpu, stats.DbCpu);
            MaxDbMem = Math.Max(MaxDbMem, stats.DbMem);
        }
    }
}

private sealed class HardwareSnapshot
{
    private HardwareSnapshot(int logicalCores, double? totalMemoryGb)
    {
        LogicalCores = logicalCores;
        TotalMemoryGb = totalMemoryGb;
    }

    public int LogicalCores { get; }
    public double? TotalMemoryGb { get; }

    public static HardwareSnapshot Capture()
    {
        var cores = Environment.ProcessorCount;
        double? totalMemoryGb = null;

        try
        {
            var info = new Microsoft.VisualBasic.Devices.ComputerInfo();
            totalMemoryGb = info.TotalPhysicalMemory / 1_073_741_824d;
        }
        catch
        {
            try
            {
                var gcInfo = GC.GetGCMemoryInfo();
                if (gcInfo.TotalAvailableMemoryBytes > 0)
                {
                    totalMemoryGb = gcInfo.TotalAvailableMemoryBytes / 1_073_741_824d;
                }
            }
            catch
            {
                // ignored
            }
        }

        return new HardwareSnapshot(cores, totalMemoryGb);
    }
}
