#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotNodeScripts.Shared;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using static PilotNodeScripts.Shared.ScriptGlobals;

var restartAll = HasFlag("--restart-all", "-r");
var skipBuild = HasFlag("--skip-build", "-s");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔧 ACTUALIZANDO CONFIGURACIÓN DE OBSERVABILIDAD");
Console.WriteLine("=================================================");
Console.ResetColor();

await StopServicesAsync(restartAll).ConfigureAwait(false);

if (!skipBuild)
{
    await RebuildApiAsync().ConfigureAwait(false);
}

await StartServicesAsync(restartAll).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("⏳ Esperando que los servicios estén listos...");
Console.ResetColor();
await Task.Delay(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

await VerifyServicesAsync().ConfigureAwait(false);
PrintSummary();

return;

bool HasFlag(params string[] options)
{
    foreach (var option in options)
    {
        if (args.Any(a => string.Equals(a, option, StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }
    }

    return false;
}

async Task StopServicesAsync(bool restart)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("⏹️  Deteniendo servicios de observabilidad...");
    Console.ResetColor();
    await RunCommandAsync("docker-compose", "stop grafana prometheus mysql-exporter").ConfigureAwait(false);

    if (restart)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("⏹️  Deteniendo todos los servicios...");
        Console.ResetColor();
        await RunCommandAsync("docker-compose", "down").ConfigureAwait(false);
    }
}

async Task RebuildApiAsync()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("🔨 Instalando dependencias del API...");
    Console.ResetColor();

    try
    {
        await RunCommandAsync("npm", "install", workingDirectory: "api").ConfigureAwait(false);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Dependencias instaladas");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"⚠️  Error instalando dependencias: {ex.Message}");
        Console.ResetColor();
    }

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("🔨 Rebuilding API container...");
    Console.ResetColor();
    await RunCommandAsync("docker-compose", "build --no-cache api").ConfigureAwait(false);
}

async Task StartServicesAsync(bool restart)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("🚀 Iniciando servicios de observabilidad...");
    Console.ResetColor();

    var args = restart ? "up -d" : "up -d grafana prometheus mysql-exporter";
    await RunCommandAsync("docker-compose", args).ConfigureAwait(false);
}

async Task VerifyServicesAsync()
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("🔍 Verificando servicios...");
    Console.ResetColor();

    var services = new Dictionary<string, string>
    {
        ["Grafana"] = "http://localhost:3001/api/health",
        ["Prometheus"] = "http://localhost:9090/-/healthy",
        ["API"] = "http://localhost:3000/health"
    };

    foreach (var (name, url) in services)
    {
        if (await CheckServiceAsync(url).ConfigureAwait(false))
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  ✅ {name}: OK");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ❌ {name}: ERROR - {url}");
        }

        Console.ResetColor();
    }
}

async Task<bool> CheckServiceAsync(string url)
{
    try
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        using var response = await client.GetAsync(url).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return false;
        }

        var isJson = response.Content.Headers.ContentType?.MediaType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true;
        if (isJson)
        {
            var apiResponse = await ApiGet(url).ConfigureAwait(false);
            if (apiResponse.StatusCode != 200)
            {
                return false;
            }

            if (apiResponse.TryGetValue("ok", out var okValue) && okValue is bool { } ok)
            {
                return ok;
            }
        }

        return true;
    }
    catch
    {
        return false;
    }
}

async Task RunCommandAsync(string command, string arguments, string? workingDirectory = null)
{
    var info = new ProcessStartInfo
    {
        FileName = command,
        Arguments = arguments,
        WorkingDirectory = workingDirectory ?? Environment.CurrentDirectory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };

    using var process = new Process { StartInfo = info };
    var output = new List<string>();
    var errors = new List<string>();

    process.OutputDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
        {
            lock (output)
            {
                output.Add(e.Data);
            }
        }
    };

    process.ErrorDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
        {
            lock (errors)
            {
                errors.Add(e.Data);
            }
        }
    };

    if (!process.Start())
    {
        throw new InvalidOperationException($"No se pudo iniciar el comando '{command}'.");
    }

    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    await process.WaitForExitAsync().ConfigureAwait(false);

    if (output.Count > 0)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        foreach (var line in output)
        {
            Console.WriteLine(line);
        }
        Console.ResetColor();
    }

    if (process.ExitCode != 0)
    {
        var errorMessage = errors.Count > 0 ? string.Join(Environment.NewLine, errors) : $"Comando '{command}' finalizó con código {process.ExitCode}.";
        throw new InvalidOperationException(errorMessage);
    }
}

void PrintSummary()
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("🎉 OBSERVABILIDAD ACTUALIZADA");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine();
    Console.WriteLine("🔗 Enlaces disponibles:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("   📊 Grafana:       http://localhost:3001 (admin/admin)");
    Console.WriteLine("   📈 Prometheus:    http://localhost:9090");
    Console.WriteLine("   🔍 Jaeger:        http://localhost:16686");
    Console.WriteLine("   🚀 API:           http://localhost:3000");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine();
    Console.WriteLine("📋 Dashboards disponibles en Grafana:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("   • Vacation System - Benchmark Monitor");
    Console.WriteLine("   • Vacation API - Performance & Artillery Metrics");
    Console.ResetColor();

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine();
    Console.WriteLine("💡 Para benchmarks con observabilidad:");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("   pwsh .\\scripts\\benchmark-with-observability.ps1 -CollectObservability");
    Console.ResetColor();
}
