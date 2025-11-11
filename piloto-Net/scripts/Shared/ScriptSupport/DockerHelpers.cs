namespace PilotScripts.Shared;

using System.Diagnostics;
using System.Text;

public static class DockerHelpers
{
    /// <summary>
    /// Execute PostgreSQL query in Docker container.
    /// </summary>
    public static Task<string> PostgreSqlQuery(string query, string containerName = "dotnet-postgres")
        => ExecuteCommand("docker", BuildPsqlArguments(query, containerName));

    /// <summary>
    /// Execute MySQL query in Docker container.
    /// </summary>
    public static Task<string> MySqlQuery(string query, string containerName = "nodejs-mysql-1")
        => ExecuteCommand("docker", BuildMySqlArguments(query, containerName));

    /// <summary>
    /// Get Docker container stats in a single call.
    /// </summary>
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

    /// <summary>
    /// Execute shell command and return captured output.
    /// </summary>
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

    private static string BuildPsqlArguments(string query, string containerName)
    {
        var singleLine = ToSingleLine(query);
        return $"exec -i {containerName} psql -U app -d vacations -t -c \"{singleLine}\"";
    }

    private static string BuildMySqlArguments(string query, string containerName)
    {
        var singleLine = ToSingleLine(query);
        return $"exec -i {containerName} mysql -uroot -proot vacations -N -e \"{singleLine}\"";
    }

    private static string ToSingleLine(string query)
        => query.Replace("\r\n", " ").Replace("\n", " ");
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

    public static async Task<ResourceStats> GetStats(string apiContainer = "dotnet-api", string dbContainer = "dotnet-postgres")
    {
        try
        {
            var apiStats = await DockerHelpers.GetContainerStats(apiContainer).ConfigureAwait(false);
            var dbStats = await DockerHelpers.GetContainerStats(dbContainer).ConfigureAwait(false);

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
}
