#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

var options = BenchmarkOptions.Parse(args);

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("===============================================");
Console.WriteLine("  Node.js Benchmark - Simple Version");
Console.WriteLine("===============================================");
Console.ResetColor();
Console.WriteLine();

var targetBase = options.Target.TrimEnd('/');
var healthUrl = $"{targetBase}/health";

using var httpClient = new HttpClient
{
    Timeout = TimeSpan.FromSeconds(5)
};

try
{
    var healthResponse = await httpClient.GetAsync(healthUrl).ConfigureAwait(false);
    if (!healthResponse.IsSuccessStatusCode)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Health check failed at {healthUrl} (status {(int)healthResponse.StatusCode}).");
        Console.ResetColor();
        return 1;
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✔ Node.js API is reachable");
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"✘ Unable to reach {healthUrl}: {ex.Message}");
    Console.ResetColor();
    return 1;
}

var endpoint = $"{targetBase}/requests/day";
var requestPayload = new
{
    periodIdHex = "507f1f77bcf86cd799439011507f1f77",
    deptIdHex = "507f191e810c19729de860ea507f191e",
    employeeIdHex = "2b97b7015a0bceabd0991088da8b1d06",
    day = "2024-03-15"
};
var payloadJson = JsonSerializer.Serialize(requestPayload);

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"Running {options.Requests} requests with {options.Concurrent} concurrent workers against {endpoint}");
Console.ResetColor();

var stopwatch = Stopwatch.StartNew();
var timings = new ConcurrentBag<double>();
var successCount = 0;
var errorCount = 0;

int baseRequests = options.Requests / options.Concurrent;
int remainder = options.Requests % options.Concurrent;

var tasks = Enumerable.Range(0, options.Concurrent).Select(async workerIndex =>
{
    var iterations = baseRequests + (workerIndex < remainder ? 1 : 0);

    for (var i = 0; i < iterations; i++)
    {
        try
        {
            using var content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
            var singleRequest = Stopwatch.StartNew();
            using var response = await httpClient.PostAsync(endpoint, content).ConfigureAwait(false);
            singleRequest.Stop();

            if (response.IsSuccessStatusCode)
            {
                Interlocked.Increment(ref successCount);
                timings.Add(singleRequest.Elapsed.TotalMilliseconds);
            }
            else
            {
                Interlocked.Increment(ref errorCount);
            }
        }
        catch
        {
            Interlocked.Increment(ref errorCount);
        }
    }
});

await Task.WhenAll(tasks).ConfigureAwait(false);
stopwatch.Stop();

var totalCompleted = successCount;
var totalDurationSeconds = stopwatch.Elapsed.TotalSeconds;
var requestsPerSecond = totalDurationSeconds > 0
    ? Math.Round(totalCompleted / totalDurationSeconds, 2)
    : 0;

Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("Benchmark complete");
Console.ResetColor();
Console.WriteLine("-----------------");
Console.WriteLine($"Completed requests : {totalCompleted}");
Console.WriteLine($"Errors             : {errorCount}");
Console.WriteLine($"Duration (s)       : {Math.Round(totalDurationSeconds, 2)}");
Console.WriteLine($"Requests per second: {requestsPerSecond}");

if (!timings.IsEmpty)
{
    var snapshot = timings.ToArray();
    Array.Sort(snapshot);
    var average = Math.Round(snapshot.Average(), 2);
    var minimum = Math.Round(snapshot.First(), 2);
    var maximum = Math.Round(snapshot.Last(), 2);
    var percentileIndex = (int)Math.Clamp(Math.Ceiling(snapshot.Length * 0.95) - 1, 0, snapshot.Length - 1);
    var p95 = Math.Round(snapshot[percentileIndex], 2);

    Console.WriteLine();
    Console.WriteLine("Latency (ms)");
    Console.WriteLine("------------");
    Console.WriteLine($"Average : {average}");
    Console.WriteLine($"Minimum : {minimum}");
    Console.WriteLine($"Maximum : {maximum}");
    Console.WriteLine($"P95     : {p95}");
}
else
{
    Console.WriteLine();
    Console.WriteLine("No successful requests recorded - latency metrics unavailable.");
}

return errorCount == 0 ? 0 : 1;

sealed record BenchmarkOptions(int Requests, int Concurrent, string Target)
{
    public static BenchmarkOptions Parse(string[] args)
    {
        var requests = 1000;
        var concurrent = 32;
        var target = "http://localhost:3000";

        for (var index = 0; index < args.Length; index++)
        {
            var argument = args[index];
            switch (argument)
            {
                case "--requests":
                case "-r":
                    requests = ParsePositiveInt(ReadValue(args, ref index), "requests");
                    break;
                case "--concurrent":
                case "-c":
                    concurrent = ParsePositiveInt(ReadValue(args, ref index), "concurrent");
                    break;
                case "--target":
                case "-t":
                    target = ReadValue(args, ref index);
                    break;
                default:
                    if (argument.StartsWith("--requests=", StringComparison.OrdinalIgnoreCase))
                    {
                        requests = ParsePositiveInt(argument["--requests=".Length..], "requests");
                    }
                    else if (argument.StartsWith("--concurrent=", StringComparison.OrdinalIgnoreCase))
                    {
                        concurrent = ParsePositiveInt(argument["--concurrent=".Length..], "concurrent");
                    }
                    else if (argument.StartsWith("--target=", StringComparison.OrdinalIgnoreCase))
                    {
                        target = argument["--target=".Length..];
                    }
                    else
                    {
                        throw new ArgumentException($"Unknown argument '{argument}'.");
                    }

                    break;
            }
        }

        requests = Math.Max(1, requests);
        concurrent = Math.Max(1, concurrent);

        return new BenchmarkOptions(requests, concurrent, string.IsNullOrWhiteSpace(target) ? "http://localhost:3000" : target);
    }

    private static string ReadValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for '{args[index]}'.");
        }

        index++;
        return args[index];
    }

    private static int ParsePositiveInt(string? value, string name)
    {
        return int.TryParse(value, out var parsed) && parsed > 0
            ? parsed
            : throw new ArgumentException($"Invalid value '{value}' for '{name}'.");
    }
}
