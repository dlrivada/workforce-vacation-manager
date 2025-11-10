#!/usr/bin/env dotnet-script
// DockerHelpers.csx
// Docker and MongoDB helpers for piloto-0 (baseline) scripts

using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

public static class DockerHelpers
{
    /// <summary>
    /// Execute MongoDB query via Docker
    /// </summary>
    public static async Task<string> MongoQuery(string query, string containerName = "piloto0-mongo")
    {
        // Escape quotes for shell
        var escapedQuery = query.Replace("\"", "\\\"").Replace("'", "\\'");
        var command = $"docker exec {containerName} mongosh vacations --quiet --eval \"{escapedQuery}\"";

        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c {command}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        var error = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode != 0)
        {
            throw new Exception($"MongoDB query failed: {error}");
        }

        return output;
    }

    /// <summary>
    /// Get container stats (CPU and Memory usage)
    /// </summary>
    public static async Task<ContainerStats> GetContainerStats(string containerName)
    {
        try
        {
            var command = $"docker stats {containerName} --no-stream --format \"{{{{.CPUPerc}}}}|{{{{.MemPerc}}}}\"";

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {command}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0 || string.IsNullOrWhiteSpace(output))
            {
                return new ContainerStats { CpuPercent = 0, MemoryPercent = 0 };
            }

            var parts = output.Trim().Split('|');
            var cpuStr = parts[0].Replace("%", "").Trim();
            var memStr = parts[1].Replace("%", "").Trim();

            return new ContainerStats
            {
                CpuPercent = double.TryParse(cpuStr, out var cpu) ? cpu : 0,
                MemoryPercent = double.TryParse(memStr, out var mem) ? mem : 0
            };
        }
        catch
        {
            return new ContainerStats { CpuPercent = 0, MemoryPercent = 0 };
        }
    }

    /// <summary>
    /// Check if container is running
    /// </summary>
    public static async Task<bool> IsContainerRunning(string containerName)
    {
        try
        {
            var command = $"docker ps --filter \"name={containerName}\" --format \"{{{{.Names}}}}\"";

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c {command}",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();

            return output.Trim().Contains(containerName);
        }
        catch
        {
            return false;
        }
    }
}

public class ContainerStats
{
    public double CpuPercent { get; set; }
    public double MemoryPercent { get; set; }
}

public class ResourceStats
{
    public double ApiCpu { get; set; }
    public double ApiMem { get; set; }
    public double DbCpu { get; set; }
    public double DbMem { get; set; }

    public static async Task<ResourceStats> GetStats(string apiContainer = "piloto0-api", string dbContainer = "piloto0-mongo")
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
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"API: CPU {Math.Round(ApiCpu, 1)}% | Memory {Math.Round(ApiMem, 1)}%");
        Console.WriteLine($"DB:  CPU {Math.Round(DbCpu, 1)}% | Memory {Math.Round(DbMem, 1)}%");
        Console.ResetColor();
    }
}
