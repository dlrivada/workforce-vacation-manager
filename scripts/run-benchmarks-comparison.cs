#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using static PilotScripts.Shared.ScriptGlobals;

const int SequentialRequests = 100;
const int ConcurrentUsers = 10;
const int RequestsPerUser = 10;

var nodeEnvironment = new ApiEnvironment(
    ApiKind.Node,
    "Node.js",
    "http://localhost:3000",
    "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    Path.Combine(Environment.CurrentDirectory, "piloto-NodeJs"),
    DockerHelpers.NodeApiContainer,
    DockerHelpers.NodeDbContainer,
    new[]
    {
        "2025-10-15","2025-10-16","2025-10-17","2025-10-18","2025-10-19",
        "2025-10-20","2025-10-21","2025-10-22","2025-10-23","2025-10-24"
    },
    "2025-10-15");

var dotnetEnvironment = new ApiEnvironment(
    ApiKind.DotNet,
    ".NET",
    "https://localhost:5000",
    "11111111111111111111111111111111",
    "22222222222222222222222222222222",
    Path.Combine(Environment.CurrentDirectory, "piloto-Net"),
    DockerHelpers.DotNetApiContainer,
    DockerHelpers.DotNetDbContainer,
    new[]
    {
        "2023-01-01","2023-01-02","2023-01-03","2023-01-04","2023-01-05",
        "2023-01-06","2023-01-07","2023-01-08","2023-01-09","2023-01-10"
    },
    "2023-01-01");

WriteHeader("Comparativa de Rendimiento: Node.js vs .NET");

await EnsureApiAsync(nodeEnvironment).ConfigureAwait(false);
await EnsureApiAsync(dotnetEnvironment).ConfigureAwait(false);

Console.WriteLine("\nPreparando datos de prueba...");
await ResetDataAsync(nodeEnvironment).ConfigureAwait(false);
await ResetDataAsync(dotnetEnvironment).ConfigureAwait(false);

WriteSection("Prueba de Rendimiento Secuencial");
var nodeSequential = await RunSequentialBenchmarkAsync(nodeEnvironment, SequentialRequests).ConfigureAwait(false);
var dotnetSequential = await RunSequentialBenchmarkAsync(dotnetEnvironment, SequentialRequests).ConfigureAwait(false);
PrintSequentialResults(nodeSequential, dotnetSequential);

WriteSection("Prueba de Concurrencia");
var nodeConcurrency = await RunConcurrencyTestAsync(nodeEnvironment, ConcurrentUsers, RequestsPerUser).ConfigureAwait(false);
var dotnetConcurrency = await RunConcurrencyTestAsync(dotnetEnvironment, ConcurrentUsers, RequestsPerUser).ConfigureAwait(false);
PrintConcurrencyResults(nodeConcurrency, dotnetConcurrency);

PrintSummary(nodeSequential, dotnetSequential, nodeConcurrency, dotnetConcurrency);
return;

static void WriteHeader(string title)
{
    Console.WriteLine("\n\n");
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
    Console.WriteLine($" {title} ");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ResetColor();
}

static async Task EnsureApiAsync(ApiEnvironment environment)
{
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine($"Verificando disponibilidad de {environment.Name}...");
    Console.ResetColor();

    if (await TestApiHealth(environment.BaseUrl).ConfigureAwait(false))
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ {environment.Name} disponible");
        Console.ResetColor();
        return;
    }

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"Iniciando contenedores de {environment.Name}...");
    Console.ResetColor();

    await RunCommandAsync("docker-compose", "up -d", environment.ComposeDirectory).ConfigureAwait(false);
    await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

    if (await TestApiHealth(environment.BaseUrl).ConfigureAwait(false))
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✓ {environment.Name} disponible tras el arranque");
        Console.ResetColor();
        return;
    }

    throw new InvalidOperationException($"No se pudo iniciar {environment.Name}. Revise los contenedores.");
}

static async Task ResetDataAsync(ApiEnvironment environment)
{
    switch (environment.Kind)
    {
        case ApiKind.Node:
            await InitializeNodeDataAsync(environment).ConfigureAwait(false);
            await ResetNodeDataAsync(environment).ConfigureAwait(false);
            break;
        case ApiKind.DotNet:
            await ResetDotNetDataAsync(environment).ConfigureAwait(false);
            break;
        default:
            throw new ArgumentOutOfRangeException(nameof(environment.Kind));
    }
}

static async Task<SequentialResult> RunSequentialBenchmarkAsync(ApiEnvironment environment, int totalRequests)
{
    await ResetDataAsync(environment).ConfigureAwait(false);

    var latencies = new List<double>(totalRequests);
    var successes = 0;
    var conflicts = 0;
    var errors = 0;

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(FormattableString.Invariant($"Realizando {totalRequests} llamadas a {environment.Name}..."));
    Console.ResetColor();

    for (var i = 0; i < totalRequests; i++)
    {
        var employeeId = NewEmployeeHex();
        var day = environment.SequentialDays[i % environment.SequentialDays.Length];
        var payload = new
        {
            periodIdHex = environment.PeriodId,
            deptIdHex = environment.DeptId,
            employeeIdHex = employeeId,
            day
        };

        var response = await ApiPost($"{environment.BaseUrl}/requests/day", payload).ConfigureAwait(false);
        latencies.Add(Math.Max(response.ResponseTime, 0));

        switch (response.StatusCode)
        {
            case 200:
                successes++;
                PrintProgress('.');
                break;
            case 409:
                conflicts++;
                PrintProgress('!');
                break;
            default:
                errors++;
                PrintProgress('x', ConsoleColor.Red);
                break;
        }
    }

    Console.WriteLine();
    var average = latencies.Count > 0 ? latencies.Average() : 0;
    var min = latencies.Count > 0 ? latencies.Min() : 0;
    var max = latencies.Count > 0 ? latencies.Max() : 0;

    return new SequentialResult(environment.Name, totalRequests, successes, conflicts, errors, average, min, max);
}

static async Task<ConcurrencyResult> RunConcurrencyTestAsync(ApiEnvironment environment, int concurrentUsers, int requestsPerUser)
{
    await ResetDataAsync(environment).ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(FormattableString.Invariant($"Probando {environment.Name} con {concurrentUsers} usuarios concurrentes ({requestsPerUser} peticiones por usuario)..."));
    Console.ResetColor();

    var results = new ConcurrentBag<RequestResult>();
    var stopwatch = Stopwatch.StartNew();

    var tasks = Enumerable.Range(0, concurrentUsers)
        .Select(user => Task.Run(async () =>
        {
            var random = new Random(Guid.NewGuid().GetHashCode());
            for (var requestIndex = 0; requestIndex < requestsPerUser; requestIndex++)
            {
                var employeeId = NewEmployeeHex();
                var payload = new
                {
                    periodIdHex = environment.PeriodId,
                    deptIdHex = environment.DeptId,
                    employeeIdHex = employeeId,
                    day = environment.ConcurrencyDay
                };

                var response = await ApiPost($"{environment.BaseUrl}/requests/day", payload).ConfigureAwait(false);
                results.Add(new RequestResult(response.StatusCode, response.ResponseTime));

                var delay = random.Next(20, 51);
                await Task.Delay(delay).ConfigureAwait(false);
            }
        }))
        .ToArray();

    await Task.WhenAll(tasks).ConfigureAwait(false);
    stopwatch.Stop();

    var stats = AggregateResults(environment.Name, results.ToList(), stopwatch.Elapsed.TotalSeconds);
    PrintConcurrencyProgress(stats);
    return stats;
}

static ConcurrencyResult AggregateResults(string apiName, IReadOnlyCollection<RequestResult> requests, double totalSeconds)
{
    var total = requests.Count;
    var successes = requests.Count(r => r.StatusCode == 200);
    var conflicts = requests.Count(r => r.StatusCode == 409);
    var errors = requests.Count(r => r.StatusCode != 200 && r.StatusCode != 409);
    var average = requests.Count > 0 ? requests.Average(r => r.ElapsedMs) : 0;
    var rps = totalSeconds > 0 ? total / totalSeconds : 0;

    return new ConcurrencyResult(apiName, total, successes, conflicts, errors, average, totalSeconds, rps);
}

static void PrintSequentialResults(SequentialResult node, SequentialResult dotnet)
{
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("\n=== Resultados de Rendimiento ===");
    Console.ResetColor();

    Console.WriteLine(FormattableString.Invariant($"{ "API",-12}{ "Resp. Promedio",-18}{ "Min",-10}{ "Max",-10}{ "Éxito",-14}{ "Conflictos",-15}{ "Errores",-10}"));
    Console.WriteLine(new string('-', 80));
    PrintSequentialRow(node);
    PrintSequentialRow(dotnet);
}

static void PrintSequentialRow(SequentialResult result)
{
    Console.ForegroundColor = result.Name.Contains(".NET", StringComparison.OrdinalIgnoreCase) ? ConsoleColor.Green : ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"{result.Name,-12}{result.AverageMs, -18:F2}{result.MinMs, -10:F2}{result.MaxMs, -10:F2}{result.Successes, -14}{result.Conflicts, -15}{result.Errors, -10}"));
    Console.ResetColor();
}

static void PrintConcurrencyResults(ConcurrencyResult node, ConcurrencyResult dotnet)
{
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("\n=== Resultados de Concurrencia ===");
    Console.ResetColor();

    Console.WriteLine(FormattableString.Invariant($"{ "API",-12}{ "RPS",-10}{ "Tiempo Medio",-18}{ "Exitosas",-12}{ "Conflictos",-15}{ "Errores",-10}"));
    Console.WriteLine(new string('-', 75));
    PrintConcurrencyRow(node);
    PrintConcurrencyRow(dotnet);
}

static void PrintConcurrencyRow(ConcurrencyResult result)
{
    Console.ForegroundColor = result.ApiName.Contains(".NET", StringComparison.OrdinalIgnoreCase) ? ConsoleColor.Green : ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"{result.ApiName,-12}{result.Rps,-10:F2}{result.AverageTimeMs,-18:F2}{result.Successes,-12}{result.Conflicts,-15}{result.Errors,-10}"));
    Console.ResetColor();
}

static void PrintSummary(SequentialResult nodeSequential, SequentialResult dotnetSequential, ConcurrencyResult nodeConcurrency, ConcurrencyResult dotnetConcurrency)
{
    var percentDiff = nodeSequential.AverageMs > 0
        ? Math.Round((nodeSequential.AverageMs - dotnetSequential.AverageMs) / nodeSequential.AverageMs * 100, 1)
        : 0;

    var rpsImprovement = nodeConcurrency.Rps > 0
        ? Math.Round((dotnetConcurrency.Rps - nodeConcurrency.Rps) / nodeConcurrency.Rps * 100, 1)
        : 0;

    WriteHeader("Conclusión");
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n📊 COMPARATIVA FINAL NODE.JS VS .NET:");
    Console.ResetColor();

    PrintSummaryLine("Peticiones secuenciales", percentDiff >= 0 ? ConsoleColor.Green : ConsoleColor.Red,
        percentDiff >= 0
            ? $".NET es {percentDiff}% más rápido"
            : $".NET es {Math.Abs(percentDiff)}% más lento");

    PrintSummaryLine("Peticiones concurrentes", rpsImprovement >= 0 ? ConsoleColor.Green : ConsoleColor.Red,
        rpsImprovement >= 0
            ? $".NET procesa {rpsImprovement}% más RPS"
            : $".NET procesa {Math.Abs(rpsImprovement)}% menos RPS");

    PrintSummaryLine("Errores totales",
        dotnetConcurrency.Errors <= nodeConcurrency.Errors ? ConsoleColor.Green : ConsoleColor.Red,
        $".NET: {dotnetConcurrency.Errors}, Node.js: {nodeConcurrency.Errors}");

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("🎯 Pruebas comparativas completadas.");
    Console.ResetColor();
}

static void PrintSummaryLine(string label, ConsoleColor color, string message)
{
    Console.ForegroundColor = ConsoleColor.White;
    Console.Write("- {0}: ", label);
    Console.ForegroundColor = color;
    Console.WriteLine(message);
    Console.ResetColor();
}

static void PrintProgress(char symbol, ConsoleColor color = ConsoleColor.Green)
{
    Console.ForegroundColor = color;
    Console.Write(symbol);
    Console.ResetColor();
}

static void PrintConcurrencyProgress(ConcurrencyResult result)
{
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine(FormattableString.Invariant($"  Total: {result.TotalRequests} | Exitosas: {result.Successes} | Conflictos: {result.Conflicts} | Errores: {result.Errors}"));
    Console.ResetColor();
}

static async Task InitializeNodeDataAsync(ApiEnvironment environment)
{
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

    await DockerHelpers.MySqlQuery(insertDays, environment.DbContainer).ConfigureAwait(false);
    await DockerHelpers.MySqlQuery(resetSlots, environment.DbContainer).ConfigureAwait(false);
}

static async Task ResetNodeDataAsync(ApiEnvironment environment)
{
    var query = """
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL
        WHERE id IS NOT NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

    await DockerHelpers.MySqlQuery(query, environment.DbContainer).ConfigureAwait(false);
}

static async Task ResetDotNetDataAsync(ApiEnvironment environment)
{
    var query = """
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

    await DockerHelpers.PostgreSqlQuery(query, environment.DbContainer).ConfigureAwait(false);
}

static async Task RunCommandAsync(string command, string arguments, string workingDirectory)
{
    var processInfo = new ProcessStartInfo
    {
        FileName = command,
        Arguments = arguments,
        WorkingDirectory = workingDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    using var process = new Process { StartInfo = processInfo };
    var output = new List<string>();
    var error = new List<string>();

    process.OutputDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
        {
            output.Add(e.Data);
        }
    };

    process.ErrorDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
        {
            error.Add(e.Data);
        }
    };

    if (!process.Start())
    {
        throw new InvalidOperationException(FormattableString.Invariant($"No se pudo iniciar el proceso '{command}'."));
    }

    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    await process.WaitForExitAsync().ConfigureAwait(false);

    if (process.ExitCode != 0)
    {
        var message = error.Count > 0 ? string.Join(Environment.NewLine, error) : string.Join(Environment.NewLine, output);
        throw new InvalidOperationException(message);
    }
}

sealed record ApiEnvironment(
    ApiKind Kind,
    string Name,
    string BaseUrl,
    string PeriodId,
    string DeptId,
    string ComposeDirectory,
    string ApiContainer,
    string DbContainer,
    string[] SequentialDays,
    string ConcurrencyDay);

enum ApiKind
{
    Node,
    DotNet
}

sealed record SequentialResult(
    string Name,
    int TotalRequests,
    int Successes,
    int Conflicts,
    int Errors,
    double AverageMs,
    double MinMs,
    double MaxMs);

sealed record ConcurrencyResult(
    string ApiName,
    int TotalRequests,
    int Successes,
    int Conflicts,
    int Errors,
    double AverageTimeMs,
    double TotalTimeSeconds,
    double Rps);

sealed record RequestResult(int StatusCode, double ElapsedMs);
