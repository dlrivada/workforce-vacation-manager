#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotNodeScripts.Shared;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

var options = Environment.GetCommandLineArgs()[1..];
var durationSeconds = GetIntOption(options, "--duration", 300);
var intervalSeconds = Math.Max(1, GetIntOption(options, "--interval", 5));
var apiContainer = GetStringOption(options, "--api-container", "nodejs-api") ?? "nodejs-api";
var dbContainer = GetStringOption(options, "--db-container", "nodejs-mysql") ?? "nodejs-mysql";
var disableCsv = HasFlag(options, "--no-csv");
var csvPathOption = GetStringOption(options, "--csv", null);

var totalDuration = TimeSpan.FromSeconds(Math.Max(1, durationSeconds));
var interval = TimeSpan.FromSeconds(intervalSeconds);
var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"Starting system monitor for {(int)totalDuration.TotalSeconds} seconds (interval {intervalSeconds}s)...");
Console.WriteLine($"API container: {apiContainer} | DB container: {dbContainer}");
Console.WriteLine(disableCsv ? "CSV output disabled" : "CSV output enabled");
Console.ResetColor();

var samples = new List<MonitorSample>();
var stopwatch = Stopwatch.StartNew();
var endTime = DateTime.UtcNow + totalDuration;

while (!cancellation.IsCancellationRequested)
{
    var sample = await CollectSample(apiContainer, dbContainer).ConfigureAwait(false);
    samples.Add(sample);

    var elapsed = stopwatch.Elapsed;
    WriteLive(sample, elapsed);

    if (DateTime.UtcNow >= endTime)
    {
        break;
    }

    var remaining = endTime - DateTime.UtcNow;
    if (remaining <= TimeSpan.Zero)
    {
        break;
    }

    var wait = remaining < interval ? remaining : interval;

    try
    {
        await Task.Delay(wait, cancellation.Token).ConfigureAwait(false);
    }
    catch (TaskCanceledException)
    {
        break;
    }
}

stopwatch.Stop();

if (cancellation.IsCancellationRequested)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Sampling cancelled by user input.");
    Console.ResetColor();
}

PrintSummary(samples);

if (!disableCsv && samples.Count > 0)
{
    var csvPath = ResolveCsvPath(csvPathOption);
    await PersistCsv(samples, csvPath).ConfigureAwait(false);
}

return;

static async Task<MonitorSample> CollectSample(string apiContainer, string dbContainer)
{
    var hostCpu = await SampleHostCpuPercent().ConfigureAwait(false);
    var (totalMem, availableMem) = GetMemoryStatusMb();
    var usedMem = Math.Max(totalMem - availableMem, 0);
    var hostMemPercent = totalMem > 0 ? (usedMem / totalMem) * 100 : 0;

    var containerStats = await ResourceStats.GetStats(apiContainer, dbContainer).ConfigureAwait(false);
    var dbConnections = await TryGetActiveConnections(dbContainer).ConfigureAwait(false);

    return new MonitorSample
    {
        Timestamp = DateTime.UtcNow,
        HostCpu = hostCpu,
        HostMemoryPercent = hostMemPercent,
        HostMemoryUsedMb = usedMem,
        ApiCpuPercent = containerStats.ApiCpu,
        ApiMemoryPercent = containerStats.ApiMem,
        DbCpuPercent = containerStats.DbCpu,
        DbMemoryPercent = containerStats.DbMem,
        DbConnections = dbConnections
    };
}

static int GetIntOption(string[] arguments, string name, int defaultValue)
{
    var value = GetStringOption(arguments, name, null);
    if (value is not null && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
    {
        return parsed;
    }

    return defaultValue;
}

static string? GetStringOption(string[] arguments, string name, string? defaultValue)
{
    for (var i = 0; i < arguments.Length; i++)
    {
        var argument = arguments[i];
        if (string.Equals(argument, name, StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 < arguments.Length)
            {
                return arguments[i + 1];
            }

            return defaultValue;
        }

        if (argument.StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
        {
            return argument[(name.Length + 1)..];
        }
    }

    return defaultValue;
}

static bool HasFlag(string[] arguments, string name)
{
    foreach (var argument in arguments)
    {
        if (string.Equals(argument, name, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
    }

    return false;
}

static async Task<int> TryGetActiveConnections(string dbContainer)
{
    try
    {
        var output = await DockerHelpers.MySqlQuery("SHOW STATUS LIKE 'Threads_connected';", dbContainer).ConfigureAwait(false);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines)
        {
            var parts = line.Split('\t', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 2 &&
                parts[0].Equals("Threads_connected", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }
        }
    }
    catch
    {
        // Best-effort metric; return sentinel value when unavailable.
    }

    return -1;
}

static async Task<double> SampleHostCpuPercent()
{
    try
    {
        var psi = new ProcessStartInfo
        {
            FileName = "typeperf",
            Arguments = "\"\\Processor(_Total)\\% Processor Time\" -sc 1",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        if (process is null)
        {
            return 0;
        }

        var output = await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
        await process.WaitForExitAsync().ConfigureAwait(false);

        if (process.ExitCode != 0)
        {
            return 0;
        }

        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Length < 2)
        {
            return 0;
        }

        var lastLine = lines[^1];
        var commaIndex = lastLine.LastIndexOf(',');
        var valuePart = commaIndex >= 0
            ? lastLine[(commaIndex + 1)..]
            : lastLine;

        valuePart = valuePart.Trim().Trim('"');

        if (double.TryParse(valuePart, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
        {
            return Math.Round(result, 2);
        }
    }
    catch
    {
        // Ignore sampling errors and fallback to zero.
    }

    return 0;
}

static (double Total, double Available) GetMemoryStatusMb()
{
    var status = new MemoryStatusEx
    {
        Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
    };

    if (NativeMethods.GlobalMemoryStatusEx(ref status))
    {
        var total = status.TotalPhys / 1024.0 / 1024.0;
        var available = status.AvailPhys / 1024.0 / 1024.0;
        return (total, available);
    }

    return (0, 0);
}

static void WriteLive(MonitorSample sample, TimeSpan elapsed)
{
    var dbConnections = sample.DbConnections >= 0
        ? sample.DbConnections.ToString(CultureInfo.InvariantCulture)
        : "N/A";

    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine(FormattableString.Invariant(
        $"[{elapsed:hh\\:mm\\:ss}] host CPU {sample.HostCpu,6:0.0}% | host RAM {sample.HostMemoryPercent,6:0.0}% ({sample.HostMemoryUsedMb,7:0} MB) | API CPU {sample.ApiCpuPercent,6:0.0}% | API RAM {sample.ApiMemoryPercent,6:0.0}% | DB CPU {sample.DbCpuPercent,6:0.0}% | DB RAM {sample.DbMemoryPercent,6:0.0}% | DB conns {dbConnections}"
    ));
    Console.ResetColor();
}

static void PrintSummary(List<MonitorSample> samples)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("MONITOR SUMMARY");
    Console.WriteLine("================");

    if (samples.Count == 0)
    {
        Console.WriteLine("No samples collected.");
        Console.ResetColor();
        return;
    }

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(FormattableString.Invariant($"Samples: {samples.Count}"));
    Console.WriteLine(FormattableString.Invariant($"Host CPU avg {samples.Average(s => s.HostCpu):0.0}% | max {samples.Max(s => s.HostCpu):0.0}%"));
    Console.WriteLine(FormattableString.Invariant($"Host RAM avg {samples.Average(s => s.HostMemoryPercent):0.0}% | max {samples.Max(s => s.HostMemoryPercent):0.0}%"));
    Console.WriteLine(FormattableString.Invariant($"API CPU avg {samples.Average(s => s.ApiCpuPercent):0.0}% | max {samples.Max(s => s.ApiCpuPercent):0.0}%"));
    Console.WriteLine(FormattableString.Invariant($"API RAM avg {samples.Average(s => s.ApiMemoryPercent):0.0}% | max {samples.Max(s => s.ApiMemoryPercent):0.0}%"));
    Console.WriteLine(FormattableString.Invariant($"DB CPU avg {samples.Average(s => s.DbCpuPercent):0.0}% | max {samples.Max(s => s.DbCpuPercent):0.0}%"));
    Console.WriteLine(FormattableString.Invariant($"DB RAM avg {samples.Average(s => s.DbMemoryPercent):0.0}% | max {samples.Max(s => s.DbMemoryPercent):0.0}%"));

    var validConnections = samples.Where(s => s.DbConnections >= 0).ToList();
    if (validConnections.Count > 0)
    {
        Console.WriteLine(FormattableString.Invariant($"DB connections avg {validConnections.Average(s => s.DbConnections):0.0} | max {validConnections.Max(s => s.DbConnections)}"));
    }
    else
    {
        Console.WriteLine("DB connections unavailable during sampling.");
    }

    Console.ResetColor();
}

static async Task PersistCsv(List<MonitorSample> samples, string filePath)
{
    try
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var builder = new StringBuilder();
        builder.AppendLine("timestamp,host_cpu,host_memory_percent,host_memory_used_mb,api_cpu_percent,api_memory_percent,db_cpu_percent,db_memory_percent,db_connections");

        foreach (var sample in samples)
        {
            builder.AppendLine(string.Join(',',
                sample.Timestamp.ToString("O", CultureInfo.InvariantCulture),
                sample.HostCpu.ToString("0.00", CultureInfo.InvariantCulture),
                sample.HostMemoryPercent.ToString("0.00", CultureInfo.InvariantCulture),
                sample.HostMemoryUsedMb.ToString("0.##", CultureInfo.InvariantCulture),
                sample.ApiCpuPercent.ToString("0.00", CultureInfo.InvariantCulture),
                sample.ApiMemoryPercent.ToString("0.00", CultureInfo.InvariantCulture),
                sample.DbCpuPercent.ToString("0.00", CultureInfo.InvariantCulture),
                sample.DbMemoryPercent.ToString("0.00", CultureInfo.InvariantCulture),
                sample.DbConnections >= 0 ? sample.DbConnections.ToString(CultureInfo.InvariantCulture) : string.Empty));
        }

        await File.WriteAllTextAsync(filePath, builder.ToString()).ConfigureAwait(false);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Data saved to: {filePath}");
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"WARNING: could not persist CSV: {ex.Message}");
    }
    finally
    {
        Console.ResetColor();
    }
}

static string ResolveCsvPath(string? option)
{
    if (!string.IsNullOrWhiteSpace(option))
    {
        return Path.GetFullPath(option);
    }

    var folder = Path.Combine(AppContext.BaseDirectory, "benchmark-results");
    var fileName = $"system-monitor-{DateTime.UtcNow:yyyy-MM-dd_HH-mm-ss}.csv";
    return Path.Combine(folder, fileName);
}

record MonitorSample
{
    public DateTime Timestamp { get; init; }
    public double HostCpu { get; init; }
    public double HostMemoryPercent { get; init; }
    public double HostMemoryUsedMb { get; init; }
    public double ApiCpuPercent { get; init; }
    public double ApiMemoryPercent { get; init; }
    public double DbCpuPercent { get; init; }
    public double DbMemoryPercent { get; init; }
    public int DbConnections { get; init; }
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
struct MemoryStatusEx
{
    public uint Length;
    public uint MemoryLoad;
    public ulong TotalPhys;
    public ulong AvailPhys;
    public ulong TotalPageFile;
    public ulong AvailPageFile;
    public ulong TotalVirtual;
    public ulong AvailVirtual;
    public ulong AvailExtendedVirtual;
}

static class NativeMethods
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);
}
