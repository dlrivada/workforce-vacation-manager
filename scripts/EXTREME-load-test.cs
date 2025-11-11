#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using static PilotScripts.Shared.ScriptGlobals;

const int WorkersPerPilot = 50;
const int DurationMinutes = 3;
const int ResetIntervalSeconds = 20;
const string PeriodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string DeptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

var nodePilot = new PilotConfiguration(
    "Node.js",
    "http://localhost:3000",
    new[] { "2025-11-01", "2025-11-02", "2025-11-03", "2025-11-04", "2025-11-05" });

var dotnetPilot = new PilotConfiguration(
    ".NET",
    "https://localhost:5000",
    new[] { "2025-11-01", "2025-11-02", "2025-11-03", "2025-11-04", "2025-11-05" });

var pilots = new[]
{
    new PilotState(nodePilot, new PilotMetrics(nodePilot.Name)),
    new PilotState(dotnetPilot, new PilotMetrics(dotnetPilot.Name))
};

PrintBanner();
PrintInstructions();
await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📋 Bootstrap inicial...");
Console.ResetColor();
var resetCount = 0;
await BootstrapAllAsync(pilots).ConfigureAwait(false);
resetCount++;
PrintResetMessage(resetCount);

var duration = TimeSpan.FromMinutes(DurationMinutes);
var startTime = DateTime.UtcNow;
var cts = new CancellationTokenSource(duration);
var token = cts.Token;

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine(FormattableString.Invariant($"🔥 Lanzando {WorkersPerPilot} workers para Node.js..."));
Console.ResetColor();
var nodeWorkers = StartWorkers(pilots[0], token);

Console.ForegroundColor = ConsoleColor.Blue;
Console.WriteLine(FormattableString.Invariant($"🔥 Lanzando {WorkersPerPilot} workers para .NET..."));
Console.ResetColor();
var dotnetWorkers = StartWorkers(pilots[1], token);

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Red;
Console.WriteLine("⚡ 100 WORKERS EN EJECUCIÓN");
Console.ResetColor();
Console.ForegroundColor = ConsoleColor.White;
Console.WriteLine("   Node.js: 50 workers | .NET: 50 workers");
Console.ResetColor();
Console.WriteLine();

var monitorTask = MonitorProgressAsync(startTime, duration, pilots, () => Volatile.Read(ref resetCount), token);
var resetTask = RunPeriodicBootstrapAsync(pilots, () => PrintResetMessage(Interlocked.Increment(ref resetCount)), token);

var allWorkers = nodeWorkers.Concat(dotnetWorkers).ToArray();
await Task.WhenAll(allWorkers).ConfigureAwait(false);
cts.Cancel();

try
{
    await Task.WhenAll(monitorTask, resetTask).ConfigureAwait(false);
}
catch (OperationCanceledException)
{
    // Expected when the cancellation token is triggered.
}

var totalDuration = DateTime.UtcNow - startTime;
PrintSummary(totalDuration, resetCount, pilots);
return;

static void PrintBanner()
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("💥💥💥 CARGA EXTREMA - 100 WORKERS 💥💥💥");
    Console.WriteLine(new string('=', 40));
    Console.ResetColor();
    Console.WriteLine();
}

static void PrintInstructions()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("⚠️  ADVERTENCIA: Este test generará ~500-1000 req/s");
    Console.WriteLine("   Puede saturar tu CPU y hardware");
    Console.ResetColor();
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("Configuración:");
    Console.ResetColor();
    Console.WriteLine("  • 50 workers para Node.js");
    Console.WriteLine("  • 50 workers para .NET");
    Console.WriteLine("  • Reset de cupos cada 20 segundos");
    Console.WriteLine("  • Duración: 3 minutos");
    Console.WriteLine("  • Objetivo: Saturar Node.js, ver .NET escalar");
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("📊 IMPORTANTE: Abre Grafana AHORA");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("   http://localhost:3002");
    Console.WriteLine("   Dashboard: Node.js vs .NET Comparative Analysis");
    Console.ResetColor();
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("Observa estos paneles durante el test:");
    Console.ResetColor();
    Console.WriteLine("  1. Eficiencia de CPU Multi-core");
    Console.WriteLine("  2. Gestión de Concurrencia - ThreadPool");
    Console.WriteLine("  3. Eficiencia: Requests por % CPU");
    Console.WriteLine("  4. Escalabilidad - Latencia p95/p99");
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("⏱️  Iniciando en 3 segundos...");
    Console.ResetColor();
    Console.WriteLine();
}

static Task RunPeriodicBootstrapAsync(IEnumerable<PilotState> pilots, Action onReset, CancellationToken token)
    => Task.Run(async () =>
    {
        var timer = new PeriodicTimer(TimeSpan.FromSeconds(ResetIntervalSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                await BootstrapAllAsync(pilots).ConfigureAwait(false);
                onReset();
            }
        }
        catch (OperationCanceledException)
        {
            // graceful shutdown
        }
        finally
        {
            timer.Dispose();
        }
    }, token);

static async Task BootstrapAllAsync(IEnumerable<PilotState> pilots)
{
    foreach (var pilot in pilots)
    {
        try
        {
            await ApiPost($"{pilot.Configuration.BaseUrl}/admin/bootstrap", new { periodIdHex = PeriodIdHex, deptIdHex = DeptIdHex }).ConfigureAwait(false);
        }
        catch
        {
            // Bootstrap puede fallar bajo carga extrema - silencio intencional
        }
    }
}

static Task[] StartWorkers(PilotState pilot, CancellationToken token)
    => Enumerable.Range(0, WorkersPerPilot)
        .Select(_ => Task.Run(() => RunWorkerAsync(pilot, token), token))
        .ToArray();

static async Task RunWorkerAsync(PilotState pilot, CancellationToken token)
{
    var days = pilot.Configuration.DayPool;
    var dayCount = days.Length;

    while (!token.IsCancellationRequested)
    {
        var day = days[Random.Shared.Next(dayCount)];
        var payload = new
        {
            periodIdHex = PeriodIdHex,
            deptIdHex = DeptIdHex,
            employeeIdHex = NewEmployeeHex(),
            day
        };

        var response = await ApiPost($"{pilot.Configuration.BaseUrl}/requests/day", payload).ConfigureAwait(false);
        pilot.Metrics.Record(response.StatusCode == 200);
    }
}

static async Task MonitorProgressAsync(DateTime startTime, TimeSpan duration, IEnumerable<PilotState> pilots, Func<int> resetProvider, CancellationToken token)
{
    var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
    var snapshot = pilots.ToArray();
    try
    {
        while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
        {
            var elapsed = DateTime.UtcNow - startTime;
            var progress = Math.Clamp(elapsed.TotalSeconds / duration.TotalSeconds, 0, 1) * 100;

            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine(FormattableString.Invariant($"   ⏳ Progreso: {progress:0}% | {elapsed.TotalSeconds:0}s / {duration.TotalSeconds:0}s | Resets: {resetProvider()}"));
            var node = snapshot[0].Metrics.TotalRequests;
            var dotnet = snapshot[^1].Metrics.TotalRequests;
            Console.WriteLine(FormattableString.Invariant($"   • Node.js total: {node:n0} | .NET total: {dotnet:n0}"));
            Console.ResetColor();
        }
    }
    catch (OperationCanceledException)
    {
        // expected when token cancels
    }
    finally
    {
        timer.Dispose();
    }
}

static void PrintResetMessage(int resetCount)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"   ♻️  Cupos renovados (#{resetCount})"));
    Console.ResetColor();
}

static void PrintSummary(TimeSpan totalDuration, int resetCount, IEnumerable<PilotState> pilots)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(new string('=', 40));
    Console.WriteLine("📊 RESULTADOS FINALES");
    Console.WriteLine(new string('=', 40));
    Console.ResetColor();
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(FormattableString.Invariant($"⏱️  Duración: {totalDuration.TotalSeconds:0}s"));
    Console.WriteLine(FormattableString.Invariant($"♻️  Resets de cupos: {resetCount}"));
    Console.ResetColor();
    Console.WriteLine();

    foreach (var pilot in pilots)
    {
        PrintPilotSummary(pilot, totalDuration);
        Console.WriteLine();
    }

    var node = pilots.First();
    var dotnet = pilots.Last();

    if (node.Metrics.TotalRequests > 0 && dotnet.Metrics.TotalRequests > 0)
    {
        var diff = (dotnet.Metrics.TotalRequests - node.Metrics.TotalRequests) / (double)node.Metrics.TotalRequests * 100;
        if (diff > 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(FormattableString.Invariant($"🏆 .NET procesó {diff:0.0}% MÁS requests que Node.js"));
        }
        else if (diff < 0)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(FormattableString.Invariant($"🏆 Node.js procesó {Math.Abs(diff):0.0}% MÁS requests que .NET"));
        }
        Console.ResetColor();
    }

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(new string('=', 40));
    Console.ResetColor();
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("💡 REVISA GRAFANA - Últimos 5 minutos:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("   http://localhost:3002");
    Console.WriteLine();
    Console.WriteLine("Con esta carga extrema deberías ver:");
    Console.ResetColor();
    Console.WriteLine("  ✅ .NET usando MÁS CPU (multi-core)");
    Console.WriteLine("  ✅ .NET ThreadPool con 20-50+ threads activos");
    Console.WriteLine("  ✅ Node.js limitado a 1 thread");
    Console.WriteLine("  ✅ .NET procesando más req/s por %CPU");
    Console.WriteLine("  ✅ Latencias: .NET mantiene bajas, Node.js puede degradarse");
    Console.ResetColor();
    Console.WriteLine();
}

static void PrintPilotSummary(PilotState pilot, TimeSpan duration)
{
    var color = pilot.Configuration.Name.Equals(".NET", StringComparison.OrdinalIgnoreCase) ? ConsoleColor.Blue : ConsoleColor.Green;
    var totalSeconds = Math.Max(duration.TotalSeconds, 1);
    var total = pilot.Metrics.TotalRequests;
    var success = pilot.Metrics.SuccessfulRequests;
    var throughput = total / totalSeconds;
    var successPerSecond = success / totalSeconds;
    var successRate = total == 0 ? 0 : success / (double)total * 100;

    Console.ForegroundColor = color;
    Console.WriteLine(pilot.Configuration.Name + ":");
    Console.ResetColor();
    Console.WriteLine(FormattableString.Invariant($"  Total requests:    {total:n0}"));
    Console.WriteLine(FormattableString.Invariant($"  Exitosas:          {success:n0} ({successRate:0.0}%)"));
    Console.WriteLine(FormattableString.Invariant($"  Throughput:        {throughput:0.00} req/s"));
    Console.WriteLine(FormattableString.Invariant($"  Exitosas/s:        {successPerSecond:0.00} req/s"));
}

sealed record PilotConfiguration(string Name, string BaseUrl, string[] DayPool);

sealed record PilotState(PilotConfiguration Configuration, PilotMetrics Metrics);

sealed class PilotMetrics
{
    private long _totalRequests;
    private long _successfulRequests;

    public PilotMetrics(string name) => Name = name;

    public string Name { get; }

    public void Record(bool success)
    {
        Interlocked.Increment(ref _totalRequests);
        if (success)
        {
            Interlocked.Increment(ref _successfulRequests);
        }
    }

    public long TotalRequests => Interlocked.Read(ref _totalRequests);
    public long SuccessfulRequests => Interlocked.Read(ref _successfulRequests);
}
