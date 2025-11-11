#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using static PilotScripts.Shared.ScriptGlobals;

const string ApiUrl = "http://localhost:3000";
const string PeriodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string DeptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string ApiContainer = DockerHelpers.NodeApiContainer;
const string DbContainer = DockerHelpers.NodeDbContainer;

var testConfigs = new[]
{
    new LoadTestConfig("Single User", 1, 30),
    new LoadTestConfig("Light Load", 3, 30),
    new LoadTestConfig("Medium Load", 8, 30)
};

var testDatePool = new[]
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

WriteHeader("Benchmark API Node.js");
Console.WriteLine("Verificando sistema...");

if (!await TestApiHealth(ApiUrl).ConfigureAwait(false))
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\n❌ La API Node.js no está disponible");
    Console.ResetColor();
    Environment.Exit(1);
}

await InitializeNodeDataAsync().ConfigureAwait(false);

var results = new List<LoadTestResult>();

foreach (var config in testConfigs)
{
    var result = await RunLoadTestAsync(config).ConfigureAwait(false);
    results.Add(result);

    if (result.Failed && result.SuccessRate < 10)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\n⚠️ Sistema saturado - deteniendo tests");
        Console.ResetColor();
        break;
    }

    Console.WriteLine("\nPausa de recuperación...");
    await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
}

WriteSection("📊 RESUMEN FINAL");
PrintSummaryTable(results);
PrintSystemLimits(results);

var summary = BenchmarkSummary.From(results);
var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    TypeInfoResolver = new DefaultJsonTypeInfoResolver()
};
var jsonPayload = JsonSerializer.Serialize(summary, jsonOptions);

await File.WriteAllTextAsync("nodejs-benchmark-results.json", jsonPayload).ConfigureAwait(false);
var scriptsPath = Path.Combine("scripts", "nodejs-benchmark-results.json");
await File.WriteAllTextAsync(scriptsPath, jsonPayload).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n🎯 Benchmark de Node.js completado. Resultados guardados en nodejs-benchmark-results.json");
Console.ResetColor();

async Task<LoadTestResult> RunLoadTestAsync(LoadTestConfig config)
{
    WriteSection(config.Name);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"Ejecutando: {config.Users} usuarios por {config.DurationSeconds} segundos"));
    Console.ResetColor();

    await ResetNodeDataAsync().ConfigureAwait(false);
    await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);

    var baseline = await ResourceStats.GetStats(ApiContainer, DbContainer).ConfigureAwait(false);
    ShowResources(baseline, "Baseline");

    var tracker = new ResourceTracker();
    var cts = new CancellationTokenSource(TimeSpan.FromSeconds(config.DurationSeconds));
    var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cts.Token);

    var startTime = DateTime.UtcNow;
    var workers = Enumerable.Range(0, config.Users)
        .Select(id => RunWorkerAsync(config, linkedCts.Token))
        .ToArray();

    var monitorTask = MonitorProgressAsync(startTime, config.DurationSeconds, tracker, linkedCts.Token);

    var workerResults = await Task.WhenAll(workers).ConfigureAwait(false);
    linkedCts.Cancel();

    try
    {
        await monitorTask.ConfigureAwait(false);
    }
    catch (OperationCanceledException)
    {
        // expected when cancellation token triggers
    }

    var finalStats = await ResourceStats.GetStats(ApiContainer, DbContainer).ConfigureAwait(false);
    ShowResources(finalStats, "Final");

    var aggregate = LoadTestResult.From(config, workerResults, tracker, finalStats);
    PrintLoadTestMetrics(aggregate);

    return aggregate;
}

async Task ResetNodeDataAsync()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nReseteando datos de prueba para Node.js...");
    Console.ResetColor();

    var query = """
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL
        WHERE id IS NOT NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

    try
    {
        await DockerHelpers.MySqlQuery(query, DbContainer).ConfigureAwait(false);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Datos reseteados correctamente");
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error al resetear datos: {ex.Message}");
    }
    finally
    {
        Console.ResetColor();
    }
}

async Task InitializeNodeDataAsync()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nInicializando datos de prueba para Node.js...");
    Console.ResetColor();

    var insertDays = """
        INSERT IGNORE INTO competition_day (id, periodId, deptId, day, algorithmVersion, seedHash, candidates)
        VALUES
            (1, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-15', 'v1', UNHEX('1234'), '[]'),
            (2, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-16', 'v1', UNHEX('1234'), '[]'),
            (3, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-17', 'v1', UNHEX('1234'), '[]'),
            (4, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-18', 'v1', UNHEX('1234'), '[]'),
            (5, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-19', 'v1', UNHEX('1234'), '[]'),
            (6, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-20', 'v1', UNHEX('1234'), '[]'),
            (7, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-21', 'v1', UNHEX('1234'), '[]'),
            (8, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-22', 'v1', UNHEX('1234'), '[]'),
            (9, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-23', 'v1', UNHEX('1234'), '[]'),
            (10, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-24', 'v1', UNHEX('1234'), '[]');
        """;

    var resetSlots = """
        TRUNCATE day_slots;
        INSERT INTO day_slots (id, period_id, dept_id, day, status, slot_no)
        SELECT CONCAT(cd.id, '-', s.slot) AS id,
               cd.periodId,
               cd.deptId,
               cd.day,
               'AVAILABLE',
               s.slot
        FROM competition_day cd
        CROSS JOIN (
            SELECT 1 AS slot UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 UNION SELECT 5 UNION
            SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9 UNION SELECT 10
        ) s
        WHERE cd.periodId = UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa')
        LIMIT 100;
        """;

    try
    {
        await DockerHelpers.MySqlQuery(insertDays, DbContainer).ConfigureAwait(false);
        await DockerHelpers.MySqlQuery(resetSlots, DbContainer).ConfigureAwait(false);

        var countOutput = await DockerHelpers.MySqlQuery(
            "SELECT COUNT(*) FROM day_slots WHERE status = 'AVAILABLE';",
            DbContainer).ConfigureAwait(false);

        var slotsCount = ParseFirstNumber(countOutput);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(FormattableString.Invariant($"Se han inicializado {slotsCount} slots disponibles"));
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error al inicializar datos: {ex.Message}");
    }
    finally
    {
        Console.ResetColor();
    }
}

static string ParseFirstNumber(string input)
{
    if (string.IsNullOrWhiteSpace(input))
    {
        return "0";
    }

    foreach (var part in input.Split(new[] { '\r', '\n', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries))
    {
        if (double.TryParse(part, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
        {
            return value.ToString("F0", CultureInfo.InvariantCulture);
        }
    }

    return "0";
}

async Task<WorkerStats> RunWorkerAsync(LoadTestConfig config, CancellationToken token)
{
    var stats = new WorkerStats();
    var random = new Random(Guid.NewGuid().GetHashCode());

    while (!token.IsCancellationRequested)
    {
        var employeeId = NewEmployeeHex();
        var day = testDatePool[stats.Requests % testDatePool.Length];

        var payload = new
        {
            periodIdHex = PeriodIdHex,
            deptIdHex = DeptIdHex,
            employeeIdHex = employeeId,
            day
        };

        Stopwatch? sw = null;
        try
        {
            sw = Stopwatch.StartNew();
            var response = await ApiPost($"{ApiUrl}/requests/day", payload).ConfigureAwait(false);
            sw.Stop();

            stats.Requests++;
            stats.TotalResponseTimeMs += sw.Elapsed.TotalMilliseconds;

            switch (response.StatusCode)
            {
                case 200:
                    stats.Successes++;
                    break;
                case 409:
                    stats.Conflicts++;
                    break;
                default:
                    stats.Errors++;
                    break;
            }
        }
        catch
        {
            if (sw is { IsRunning: true })
            {
                sw.Stop();
                stats.TotalResponseTimeMs += sw.Elapsed.TotalMilliseconds;
            }

            stats.Requests++;
            stats.Errors++;
        }

        var delay = random.Next(20, 101);
        try
        {
            await Task.Delay(delay, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            break;
        }
    }

    return stats;
}

async Task MonitorProgressAsync(DateTime start, int durationSeconds, ResourceTracker tracker, CancellationToken token)
{
    while (!token.IsCancellationRequested)
    {
        var elapsed = DateTime.UtcNow - start;
        var progress = Math.Clamp(elapsed.TotalSeconds / durationSeconds, 0, 1);
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine(FormattableString.Invariant($"  Progreso: {progress * 100:0}% ({elapsed.TotalSeconds:0}s)"));
        Console.ResetColor();

        try
        {
            var stats = await ResourceStats.GetStats(ApiContainer, DbContainer).ConfigureAwait(false);
            tracker.Track(stats);

            if (Math.Abs(progress * 100 % 50) < double.Epsilon && progress > 0)
            {
                ShowResources(stats, FormattableString.Invariant($"Current ({progress * 100:0}%)"));
            }
        }
        catch
        {
            // ignore sampling errors
        }

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            break;
        }
    }
}

static void WriteHeader(string title)
{
    Console.WriteLine("\n");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.BackgroundColor = ConsoleColor.DarkBlue;
    Console.WriteLine($" {title.ToUpperInvariant()} ");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ResetColor();
}

static void WriteSection(string title)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(FormattableString.Invariant($" {title} "));
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ResetColor();
}

static void ShowResources(ResourceStats stats, string title)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(FormattableString.Invariant($"\n--- {title} ---"));
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"API: CPU {stats.ApiCpu:F1}% | Memory {stats.ApiMem:F1}%"));
    Console.WriteLine(FormattableString.Invariant($"DB:  CPU {stats.DbCpu:F1}% | Memory {stats.DbMem:F1}%"));
    Console.ResetColor();
}

static void PrintLoadTestMetrics(LoadTestResult result)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"Total Requests: {result.TotalRequests:F0}"));
    Console.WriteLine(FormattableString.Invariant($"HTTP 200 (Success): {result.SuccessRequests:F0}"));
    Console.WriteLine(FormattableString.Invariant($"HTTP 409 (Conflict): {result.ConflictRequests:F0}"));
    Console.WriteLine(FormattableString.Invariant($"HTTP Errors: {result.ErrorRequests:F0}"));
    Console.WriteLine(FormattableString.Invariant($"Success Rate: {result.SuccessRate:F2}%"));
    Console.WriteLine(FormattableString.Invariant($"Requests/Second: {result.Rps:F2}"));
    Console.WriteLine(FormattableString.Invariant($"Avg Response Time: {result.AvgResponseTimeMs:F2} ms"));

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- PICOS DE RECURSOS ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"Max API CPU: {result.MaxApiCpu:F1}%"));
    Console.WriteLine(FormattableString.Invariant($"Max API Memory: {result.MaxApiMem:F1}%"));
    Console.WriteLine(FormattableString.Invariant($"Max DB CPU: {result.MaxDbCpu:F1}%"));
    Console.WriteLine(FormattableString.Invariant($"Max DB Memory: {result.MaxDbMem:F1}%"));
    Console.ResetColor();
}

static void PrintSummaryTable(IEnumerable<LoadTestResult> results)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"{"Test",-15}{"Users",-8}{"RPS",-10}{"Success",-10}{"Conflicts",-11}{"AvgResp(ms)",-15}{"Status",-8}"));
    Console.WriteLine(new string('-', 80));
    Console.ResetColor();

    foreach (var result in results)
    {
        var status = result.Failed ? "FAIL" : "PASS";
        Console.ForegroundColor = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;
        Console.WriteLine(FormattableString.Invariant($"{result.TestName,-15}{result.Users,-8}{result.Rps,-10:F2}{result.SuccessRequests,-10:F0}{result.ConflictRequests,-11:F0}{result.AvgResponseTimeMs,-15:F2}{status,-8}"));
        Console.ResetColor();
    }
}

static void PrintSystemLimits(IEnumerable<LoadTestResult> results)
{
    var passed = results.Where(r => !r.Failed).ToList();
    if (passed.Count > 0)
    {
        var maxUsers = passed.Max(r => r.Users);
        var maxRps = passed.Max(r => r.Rps);
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("\n--- LÍMITES DEL SISTEMA ---");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(FormattableString.Invariant($"Máximo usuarios concurrentes: {maxUsers:F0}"));
        Console.WriteLine(FormattableString.Invariant($"Máximo RPS sostenido: {maxRps:F2}"));
        Console.ResetColor();
    }

    var failed = results.Where(r => r.Failed).ToList();
    if (failed.Count > 0)
    {
        var failPoint = failed.Min(r => r.Users);
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(FormattableString.Invariant($"Punto de falla: {failPoint:F0} usuarios"));
        Console.ResetColor();
    }
}

sealed record LoadTestConfig(string Name, int Users, int DurationSeconds);

sealed record WorkerStats
{
    public int Requests { get; set; }
    public int Successes { get; set; }
    public int Conflicts { get; set; }
    public int Errors { get; set; }
    public double TotalResponseTimeMs { get; set; }
}

sealed record LoadTestResult
{
    public string TestName { get; init; } = string.Empty;
    public int Users { get; init; }
    public int DurationSeconds { get; init; }
    public double TotalRequests { get; init; }
    public double SuccessRequests { get; init; }
    public double ConflictRequests { get; init; }
    public double ErrorRequests { get; init; }
    public double SuccessRate { get; init; }
    public double Rps { get; init; }
    public double AvgResponseTimeMs { get; init; }
    public double MaxApiCpu { get; init; }
    public double MaxApiMem { get; init; }
    public double MaxDbCpu { get; init; }
    public double MaxDbMem { get; init; }
    public bool Failed { get; init; }

    public static LoadTestResult From(LoadTestConfig config, IReadOnlyCollection<WorkerStats> workerStats, ResourceTracker tracker, ResourceStats finalStats)
    {
        var totalRequests = workerStats.Sum(w => w.Requests);
        var successes = workerStats.Sum(w => w.Successes);
        var conflicts = workerStats.Sum(w => w.Conflicts);
        var errors = workerStats.Sum(w => w.Errors);
        var totalResponseTime = workerStats.Sum(w => w.TotalResponseTimeMs);

        var successRate = totalRequests == 0 ? 0 : successes * 100.0 / totalRequests;
        var avgResponse = totalRequests == 0 ? 0 : totalResponseTime / totalRequests;
        var rps = config.DurationSeconds == 0 ? 0 : totalRequests / config.DurationSeconds;

        var maxStats = tracker.GetPeaks();

        var failed = successRate < 30 || avgResponse > 2000 || maxStats.ApiCpu > 85 || maxStats.DbCpu > 85;

        return new LoadTestResult
        {
            TestName = config.Name,
            Users = config.Users,
            DurationSeconds = config.DurationSeconds,
            TotalRequests = totalRequests,
            SuccessRequests = successes,
            ConflictRequests = conflicts,
            ErrorRequests = errors,
            SuccessRate = successRate,
            Rps = rps,
            AvgResponseTimeMs = avgResponse,
            MaxApiCpu = Math.Max(maxStats.ApiCpu, finalStats.ApiCpu),
            MaxApiMem = Math.Max(maxStats.ApiMem, finalStats.ApiMem),
            MaxDbCpu = Math.Max(maxStats.DbCpu, finalStats.DbCpu),
            MaxDbMem = Math.Max(maxStats.DbMem, finalStats.DbMem),
            Failed = failed
        };
    }
}

sealed record BenchmarkSummary
{
    public string Name { get; init; } = "Node.js";
    public string Timestamp { get; init; } = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
    public double MaxRps { get; init; }
    public double MaxUsers { get; init; }
    public double AvgResponseTime { get; init; }
    public List<LoadTestResult> Tests { get; init; } = new();

    public static BenchmarkSummary From(IEnumerable<LoadTestResult> results)
    {
        var list = results.ToList();
        var passed = list.Where(r => !r.Failed).ToList();

        var maxRps = passed.Count > 0 ? passed.Max(r => r.Rps) : list.DefaultIfEmpty(new LoadTestResult()).Max(r => r.Rps);
        var maxUsers = passed.Count > 0 ? passed.Max(r => r.Users) : list.DefaultIfEmpty(new LoadTestResult()).Max(r => r.Users);
        var avgResponse = passed.Count > 0 ? passed.Average(r => r.AvgResponseTimeMs) : list.DefaultIfEmpty(new LoadTestResult()).Average(r => r.AvgResponseTimeMs);

        return new BenchmarkSummary
        {
            Tests = list,
            MaxRps = maxRps,
            MaxUsers = maxUsers,
            AvgResponseTime = avgResponse
        };
    }
}

sealed class ResourceTracker
{
    private readonly object _lock = new();
    private double _apiCpu;
    private double _apiMem;
    private double _dbCpu;
    private double _dbMem;

    public void Track(ResourceStats stats)
    {
        lock (_lock)
        {
            _apiCpu = Math.Max(_apiCpu, stats.ApiCpu);
            _apiMem = Math.Max(_apiMem, stats.ApiMem);
            _dbCpu = Math.Max(_dbCpu, stats.DbCpu);
            _dbMem = Math.Max(_dbMem, stats.DbMem);
        }
    }

    public ResourceStats GetPeaks()
    {
        lock (_lock)
        {
            return new ResourceStats
            {
                ApiCpu = _apiCpu,
                ApiMem = _apiMem,
                DbCpu = _dbCpu,
                DbMem = _dbMem
            };
        }
    }
}
