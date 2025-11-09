#!/usr/bin/env dotnet-script
// DockerHelpers.csx
// C# utilities for Docker and database operations
// Equivalent to PowerShell Invoke-PostgreSqlQuery and Invoke-MySqlQuery functions

using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;

public static class DockerHelpers
{
    /// <summary>
    /// Execute PostgreSQL query in Docker container
    /// </summary>
    public static async Task<string> PostgreSqlQuery(string query, string containerName = "piloto-net-postgres-1")
    {
        var oneLine = query.Replace("\r\n", " ").Replace("\n", " ");
        var command = $"docker";
        var arguments = $"exec -i {containerName} psql -U app -d vacations -t -c \"{oneLine}\"";

        return await ExecuteCommand(command, arguments);
    }

    /// <summary>
    /// Execute MySQL query in Docker container
    /// </summary>
    public static async Task<string> MySqlQuery(string query, string containerName = "piloto-net-mysql-1")
    {
        var oneLine = query.Replace("\r\n", " ").Replace("\n", " ");
        var command = $"docker";
        var arguments = $"exec -i {containerName} mysql -uroot -proot vacations -N -e \"{oneLine}\"";

        return await ExecuteCommand(command, arguments);
    }

    /// <summary>
    /// Get Docker container stats
    /// </summary>
    public static async Task<ContainerStats> GetContainerStats(string containerName)
    {
        var command = "docker";
        var arguments = $"stats {containerName} --no-stream --format \"{{{{.CPUPerc}}}} {{{{.MemPerc}}}}\"";

        var output = await ExecuteCommand(command, arguments);
        var parts = output.Trim().Split(' ');

        if (parts.Length >= 2)
        {
            var cpuStr = parts[0].Replace("%", "");
            var memStr = parts[1].Replace("%", "");

            if (double.TryParse(cpuStr, out var cpu) && double.TryParse(memStr, out var mem))
            {
                return new ContainerStats { CpuPercent = cpu, MemoryPercent = mem };
            }
        }

        return new ContainerStats { CpuPercent = 0, MemoryPercent = 0 };
    }

    /// <summary>
    /// Execute shell command and return output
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

        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null)
                output.AppendLine(e.Data);
        };

        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data != null)
                error.AppendLine(e.Data);
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0 && error.Length > 0)
        {
            throw new Exception($"Command failed: {error}");
        }

        return output.ToString();
    }

    /// <summary>
    /// Execute command without waiting for output (fire and forget)
    /// </summary>
    public static void ExecuteCommandAsync(string command, string arguments)
    {
        var processInfo = new ProcessStartInfo
        {
            FileName = command,
            Arguments = arguments,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        Process.Start(processInfo);
    }
}

public class ContainerStats
{
    public double CpuPercent { get; set; }
    public double MemoryPercent { get; set; }

    public override string ToString()
    {
        return $"CPU: {CpuPercent:F1}% | Memory: {MemoryPercent:F1}%";
    }
}

public class ResourceStats
{
    public double ApiCpu { get; set; }
    public double ApiMem { get; set; }
    public double DbCpu { get; set; }
    public double DbMem { get; set; }

    public static async Task<ResourceStats> GetStats(string apiContainer = "piloto-net-api-1", string dbContainer = "piloto-net-postgres-1")
    {
        try
        {
            var apiStats = await DockerHelpers.GetContainerStats(apiContainer);
            var dbStats = await DockerHelpers.GetContainerStats(dbContainer);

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
