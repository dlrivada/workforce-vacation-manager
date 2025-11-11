#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable

using System.Diagnostics;
using System.Globalization;

var options = BenchmarkOptions.Parse(args);

WriteHeader();

if (options.Down)
{
    await StopAllServicesAsync().ConfigureAwait(false);
    return;
}

try
{
    switch (options.Target)
    {
        case StartTarget.All:
            await StartObservabilityStackAsync(options).ConfigureAwait(false);
            await StartNodePilotAsync(options).ConfigureAwait(false);
            await StartDotNetPilotAsync(options).ConfigureAwait(false);
            break;
        case StartTarget.Observability:
            await StartObservabilityStackAsync(options).ConfigureAwait(false);
            break;
        case StartTarget.NodeJs:
            await StartObservabilityStackAsync(options).ConfigureAwait(false);
            await StartNodePilotAsync(options).ConfigureAwait(false);
            break;
        case StartTarget.DotNet:
            await StartObservabilityStackAsync(options).ConfigureAwait(false);
            await StartDotNetPilotAsync(options).ConfigureAwait(false);
            break;
        default:
            throw new InvalidOperationException($"Unsupported target '{options.Target}'.");
    }

    PrintSuccessSummary();
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine(FormattableString.Invariant($"✗ Error: {ex.Message}"));
    Console.ResetColor();
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Rolling back...");
    Console.ResetColor();

    await StopAllServicesAsync().ConfigureAwait(false);
    Environment.ExitCode = 1;
}

return;

static void WriteHeader()
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================");
    Console.WriteLine("  Vacation Pilots - Benchmark Setup");
    Console.WriteLine("==================================");
    Console.ResetColor();
    Console.WriteLine();
}

static async Task StartObservabilityStackAsync(BenchmarkOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("[1/3] Starting Observability Stack...");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  ├─ Grafana:    http://localhost:3001 (admin/admin)");
    Console.WriteLine("  ├─ Prometheus: http://localhost:9090");
    Console.WriteLine("  ├─ Jaeger:     http://localhost:16686");
    Console.WriteLine("  └─ Loki:       http://localhost:3100");
    Console.ResetColor();
    Console.WriteLine();

    await RunCommandAsync(
        "docker-compose",
        "-f docker-compose.observability.yml up -d",
        Environment.CurrentDirectory).ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✓ Observability stack started");
    Console.ResetColor();
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  Waiting for services to be ready...");
    Console.ResetColor();
    await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
}

static async Task StartNodePilotAsync(BenchmarkOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("[2/3] Starting Node.js Pilot...");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  ├─ API:        http://localhost:3000");
    Console.WriteLine("  ├─ Frontend:   http://localhost:5173");
    Console.WriteLine("  ├─ MySQL:      localhost:3306");
    Console.WriteLine("  └─ Metrics:    http://localhost:3000/metrics");
    Console.ResetColor();
    Console.WriteLine();

    var workingDirectory = Path.Combine(Environment.CurrentDirectory, "piloto-NodeJs");

    if (options.Rebuild)
    {
        await RunCommandAsync("docker-compose", "build --no-cache", workingDirectory).ConfigureAwait(false);
    }

    await RunCommandAsync("docker-compose", "up -d", workingDirectory).ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✓ Node.js pilot started");
    Console.ResetColor();
    Console.WriteLine();
}

static async Task StartDotNetPilotAsync(BenchmarkOptions options)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("[3/3] Starting .NET Pilot...");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  ├─ API:        https://localhost:5000");
    Console.WriteLine("  ├─ PostgreSQL: localhost:5432");
    Console.WriteLine("  ├─ Redis:      localhost:6379");
    Console.WriteLine("  └─ Metrics:    http://localhost:5000/metrics");
    Console.ResetColor();
    Console.WriteLine();

    var workingDirectory = Path.Combine(Environment.CurrentDirectory, "piloto-Net");

    if (options.Rebuild)
    {
        await RunCommandAsync("docker-compose", "build --no-cache", workingDirectory).ConfigureAwait(false);
    }

    await RunCommandAsync("docker-compose", "up -d", workingDirectory).ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✓ .NET pilot started");
    Console.ResetColor();
    Console.WriteLine();
}

static async Task StopAllServicesAsync()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Stopping all services...");
    Console.ResetColor();
    Console.WriteLine();

    var nodeCompose = Path.Combine(Environment.CurrentDirectory, "piloto-NodeJs", "docker-compose.yml");
    if (File.Exists(nodeCompose))
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Stopping Node.js pilot...");
        Console.ResetColor();
        await RunCommandAsync("docker-compose", "down", Path.GetDirectoryName(nodeCompose)!).ConfigureAwait(false);
    }

    var dotnetCompose = Path.Combine(Environment.CurrentDirectory, "piloto-Net", "docker-compose.yml");
    if (File.Exists(dotnetCompose))
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Stopping .NET pilot...");
        Console.ResetColor();
        await RunCommandAsync("docker-compose", "down", Path.GetDirectoryName(dotnetCompose)!).ConfigureAwait(false);
    }

    var observabilityCompose = Path.Combine(Environment.CurrentDirectory, "docker-compose.observability.yml");
    if (File.Exists(observabilityCompose))
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Stopping observability stack...");
        Console.ResetColor();
        await RunCommandAsync(
            "docker-compose",
            "-f docker-compose.observability.yml down",
            Environment.CurrentDirectory).ConfigureAwait(false);
    }

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✓ All services stopped");
    Console.ResetColor();
}

static void PrintSuccessSummary()
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("  ✓ Startup Complete!");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================");
    Console.ResetColor();
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("Access points:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("  • Grafana:    http://localhost:3001 (admin/admin)");
    Console.WriteLine("  • Node.js:    http://localhost:3000");
    Console.WriteLine("  • .NET:       https://localhost:5000");
    Console.WriteLine("  • Prometheus: http://localhost:9090");
    Console.WriteLine("  • Jaeger:     http://localhost:16686");
    Console.ResetColor();
    Console.WriteLine();

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("To stop all services:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  dotnet run --file start-benchmarks.cs -- --down");
    Console.ResetColor();
    Console.WriteLine();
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
        throw new InvalidOperationException(FormattableString.Invariant($"Failed to start process '{command}'."));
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

sealed record BenchmarkOptions(StartTarget Target, bool Down, bool Rebuild)
{
    public static BenchmarkOptions Parse(string[] arguments)
    {
        var target = StartTarget.All;
        var down = false;
        var rebuild = false;

        for (var i = 0; i < arguments.Length; i++)
        {
            var argument = arguments[i];
            switch (argument)
            {
                case "--target":
                    if (i + 1 >= arguments.Length)
                    {
                        throw new ArgumentException("Missing value for --target.");
                    }

                    target = ParseTarget(arguments[++i]);
                    break;
                case var s when s.StartsWith("--target=", StringComparison.OrdinalIgnoreCase):
                    target = ParseTarget(argument[("--target=".Length)..]);
                    break;
                case "--down":
                case "-d":
                    down = true;
                    break;
                case "--rebuild":
                case "-r":
                    rebuild = true;
                    break;
                default:
                    throw new ArgumentException(FormattableString.Invariant($"Unknown argument '{argument}'."));
            }
        }

        return new BenchmarkOptions(target, down, rebuild);
    }

    private static StartTarget ParseTarget(string value) => value.ToLowerInvariant() switch
    {
        "all" => StartTarget.All,
        "observability" => StartTarget.Observability,
        "nodejs" => StartTarget.NodeJs,
        "dotnet" => StartTarget.DotNet,
        _ => throw new ArgumentException(FormattableString.Invariant($"Invalid target '{value}'."))
    };
}

enum StartTarget
{
    All,
    Observability,
    NodeJs,
    DotNet
}
