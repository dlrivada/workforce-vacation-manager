namespace PilotoZeroScripts.Shared;

using System.Diagnostics;
using System.Linq;
using System.Text;

public static class DockerHelpers
{
    public static Task<string> MongoQuery(string query, string? containerName = null)
        => ExecuteCommand("docker", BuildMongoArguments(query, containerName));

    public static async Task<ContainerStats> GetContainerStats(string containerName)
    {
        var output = await ExecuteCommand("docker", $"stats {containerName} --no-stream --format \"{{{{.CPUPerc}}}} {{{{.MemPerc}}}}\"").ConfigureAwait(false);
        var parts = output.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length >= 2 &&
            double.TryParse(parts[0].Replace("%", string.Empty), out var cpu) &&
            double.TryParse(parts[1].Replace("%", string.Empty), out var mem))
        {
            return new ContainerStats { CpuPercent = cpu, MemoryPercent = mem };
        }

        return new ContainerStats { CpuPercent = 0, MemoryPercent = 0 };
    }

    public static async Task<bool> IsContainerRunning(string containerName)
    {
        var output = await ExecuteCommand("docker", $"ps --filter \"name={containerName}\" --format \"{{{{.Names}}}}\"").ConfigureAwait(false);
        return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Any(name => name.Equals(containerName, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task<string> ExecuteCommand(string command, string arguments)
    {
        var processInfo = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = processInfo };
        var output = new StringBuilder();
        var error = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                output.AppendLine(e.Data);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                error.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync().ConfigureAwait(false);

        if (process.ExitCode != 0 && error.Length > 0)
        {
            throw new InvalidOperationException($"Command failed: {error}");
        }

        return output.ToString();
    }

    private static string BuildMongoArguments(string query, string? containerName)
    {
        var resolvedContainer = ResolveContainer(containerName, "PILOTO0_DB_CONTAINER", "mongo");
        var singleLine = ToSingleLine(query);
        var escaped = singleLine.Replace("\"", "\\\"");
        return $"exec -i {resolvedContainer} mongosh vacations --quiet --eval \"{escaped}\"";
    }

    private static string ToSingleLine(string query)
    {
        var builder = new StringBuilder();
        foreach (var line in query.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(line.Trim());
        }

        return builder.ToString();
    }

    private static string ResolveContainer(string? argumentValue, string envVariable, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(argumentValue))
        {
            return argumentValue;
        }

        var envValue = Environment.GetEnvironmentVariable(envVariable);
        return !string.IsNullOrWhiteSpace(envValue) ? envValue : fallback;
    }
}

public sealed class ContainerStats
{
    public double CpuPercent { get; init; }
    public double MemoryPercent { get; init; }

    public override string ToString() => $"CPU: {CpuPercent:F1}% | Memory: {MemoryPercent:F1}%";
}

public sealed class ResourceStats
{
    public double ApiCpu { get; init; }
    public double ApiMem { get; init; }
    public double DbCpu { get; init; }
    public double DbMem { get; init; }

    public static async Task<ResourceStats> GetStats(string? apiContainer = null, string? dbContainer = null)
    {
        try
        {
            var api = ResolveContainer(apiContainer, "PILOTO0_API_CONTAINER", "legacy-api");
            var db = ResolveContainer(dbContainer, "PILOTO0_DB_CONTAINER", "mongo");

            var apiStats = await DockerHelpers.GetContainerStats(api).ConfigureAwait(false);
            var dbStats = await DockerHelpers.GetContainerStats(db).ConfigureAwait(false);

            return new ResourceStats
            {
                ApiCpu = apiStats.CpuPercent,
                ApiMem = apiStats.MemoryPercent,
                DbCpu = dbStats.CpuPercent,
                DbMem = dbStats.MemoryPercent
            };
        }
        catch
        {
            return new ResourceStats();
        }
    }

    public void Show(string title)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n--- {title} ---");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"API: CPU {ApiCpu:F1}% | Memory {ApiMem:F1}%");
        Console.WriteLine($"DB:  CPU {DbCpu:F1}% | Memory {DbMem:F1}%");
        Console.ResetColor();
    }

    private static string ResolveContainer(string? argumentValue, string envVariable, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(argumentValue))
        {
            return argumentValue;
        }

        var envValue = Environment.GetEnvironmentVariable(envVariable);
        return !string.IsNullOrWhiteSpace(envValue) ? envValue : fallback;
    }
}
