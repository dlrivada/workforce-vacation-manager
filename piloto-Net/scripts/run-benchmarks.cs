#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using static PilotScripts.Shared.ScriptGlobals;

var nodeUrl = "http://localhost:3000";
var netUrl = "https://localhost:5000";

WriteHeader("Comparativa de Rendimiento: Node.js vs .NET");

var nodeAvailable = await TestEndpoint("Node.js API", nodeUrl).ConfigureAwait(false);
var netAvailable = await TestEndpoint(".NET API", netUrl).ConfigureAwait(false);

if (!nodeAvailable || !netAvailable)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\n❌ Las dos APIs deben estar disponibles para ejecutar las pruebas comparativas");
    Console.ResetColor();
    Environment.Exit(1);
}

await ResetDataMySql().ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n=== Prueba de Rendimiento Secuencial ===");
Console.ResetColor();

var nodeStats = await MeasurePerformance("Node.js", nodeUrl, 100).ConfigureAwait(false);
var netStats = await MeasurePerformance(".NET", netUrl, 100).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Resultados de Rendimiento ===");
Console.ResetColor();

Console.WriteLine($"{"API",-10} {"Resp. Promedio",-15} {"Min",-10} {"Max",-10} {"Éxito"}");
Console.WriteLine(new string('-', 60));
Console.WriteLine($"{nodeStats.Name,-10} {nodeStats.AvgMs + " ms",-15} {nodeStats.MinMs + " ms",-10} {nodeStats.MaxMs + " ms",-10} {nodeStats.Successes}/{nodeStats.Count}");
Console.WriteLine($"{netStats.Name,-10} {netStats.AvgMs + " ms",-15} {netStats.MinMs + " ms",-10} {netStats.MaxMs + " ms",-10} {netStats.Successes}/{netStats.Count}");

var percentDiff = Math.Round(((nodeStats.AvgMs - netStats.AvgMs) / nodeStats.AvgMs) * 100, 1);
if (percentDiff > 0)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"\n➡️ .NET es {percentDiff}% más rápido que Node.js");
}
else if (percentDiff < 0)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\n➡️ .NET es {Math.Abs(percentDiff)}% más lento que Node.js");
}
else
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("\n➡️ Rendimiento similar entre ambas implementaciones");
}
Console.ResetColor();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n=== Prueba de Concurrencia (10 usuarios simultáneos) ===");
Console.ResetColor();

var nodeConcurrency = await TestConcurrency("Node.js", nodeUrl, 10, 10).ConfigureAwait(false);
var netConcurrency = await TestConcurrency(".NET", netUrl, 10, 10).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Resultados de Concurrencia ===");
Console.ResetColor();

Console.WriteLine($"{"API",-10} {"RPS",-8} {"Tiempo Medio",-15} {"Exitosas",-10} {"Conflictos",-12} {"Errores"}");
Console.WriteLine(new string('-', 70));
Console.WriteLine($"{nodeConcurrency.API,-10} {nodeConcurrency.RPS,-8} {nodeConcurrency.AvgTimeMs + " ms",-15} {nodeConcurrency.Successes,-10} {nodeConcurrency.Conflicts,-12} {nodeConcurrency.Errors}");
Console.WriteLine($"{netConcurrency.API,-10} {netConcurrency.RPS,-8} {netConcurrency.AvgTimeMs + " ms",-15} {netConcurrency.Successes,-10} {netConcurrency.Conflicts,-12} {netConcurrency.Errors}");

WriteHeader("Conclusión");
var rpsImprovement = Math.Round(((netConcurrency.RPS - nodeConcurrency.RPS) / nodeConcurrency.RPS) * 100, 1);

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("\n📊 COMPARATIVA FINAL NODE.JS VS .NET:");
Console.ResetColor();

Console.ForegroundColor = percentDiff > 0 ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine($"- Peticiones secuenciales: .NET es {percentDiff}% {(percentDiff > 0 ? "más rápido" : "más lento")}");
Console.ResetColor();

Console.ForegroundColor = rpsImprovement > 0 ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine($"- Peticiones concurrentes: .NET procesa {rpsImprovement}% {(rpsImprovement > 0 ? "más" : "menos")} RPS");
Console.ResetColor();

Console.ForegroundColor = netConcurrency.Errors <= nodeConcurrency.Errors ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine($"- Errores: .NET: {netConcurrency.Errors}, Node.js: {nodeConcurrency.Errors}");
Console.ResetColor();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n🎯 Pruebas comparativas completadas.");
Console.ResetColor();

// Supporting methods and classes

static void WriteHeader(string title)
{
    Console.WriteLine("\n");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.BackgroundColor = ConsoleColor.DarkBlue;
    Console.WriteLine($" {title.ToUpper()} ");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ResetColor();
}

static async Task<bool> TestEndpoint(string name, string url)
{
    Console.Write($"Verificando disponibilidad de {name}... ");

    try
    {
        var response = await ApiGet($"{url}/health").ConfigureAwait(false);
        if (response.StatusCode == 200)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("OK");
            Console.ResetColor();
            return true;
        }

        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error (HTTP {response.StatusCode})");
        Console.ResetColor();
        return false;
    }
    catch
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error de conexión");
        Console.ResetColor();
        return false;
    }
}

static async Task<PerformanceStats> MeasurePerformance(string name, string url, int count = 100)
{
    var times = new List<long>();
    var successes = 0;
    var errors = 0;

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\nRealizando {count} llamadas a {name}...");
    Console.ResetColor();

    for (var i = 1; i <= count; i++)
    {
        var empId = Guid.NewGuid().ToString("N");
        var day = DateTime.Now.AddDays((i % 30) + 1).ToString("yyyy-MM-dd");
        var payload = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = empId,
            day
        };

        try
        {
            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{url}/requests/day", payload).ConfigureAwait(false);
            sw.Stop();

            if (response.StatusCode == 200)
            {
                times.Add(sw.ElapsedMilliseconds);
                successes++;
            }
            else
            {
                errors++;
            }

            if (i % 10 == 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write(".");
                Console.ResetColor();
            }
        }
        catch
        {
            errors++;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("x");
            Console.ResetColor();
        }
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(" Completado");
    Console.ResetColor();

    return new PerformanceStats
    {
        Name = name,
        Count = count,
        Successes = successes,
        Errors = errors,
        AvgMs = times.Any() ? Math.Round(times.Average(), 2) : 0,
        MinMs = times.Any() ? times.Min() : 0,
        MaxMs = times.Any() ? times.Max() : 0,
        TotalMs = times.Any() ? times.Sum() : 0
    };
}

static async Task<bool> ResetDataMySql()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nReseteando datos de prueba (MySQL)...");
    Console.ResetColor();

    try
    {
        var query = """
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        """;

        await DockerHelpers.MySqlQuery(query, "nodejs-mysql").ConfigureAwait(false);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Datos reseteados correctamente");
        Console.ResetColor();
        return true;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error al resetear datos: {ex.Message}");
        Console.ResetColor();
        return false;
    }
}

static async Task<ConcurrencyJobResult> RunConcurrencyJob(string baseUrl, int numRequests, int userId)
{
    var results = new List<(long timeMs, int statusCode, bool success)>();
    var random = new Random(userId);

    for (var i = 1; i <= numRequests; i++)
    {
        var empId = Guid.NewGuid().ToString("N");
        const string day = "2025-12-25";

        var payload = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = empId,
            day
        };

        long elapsedMs;
        int statusCode;
        bool success;

        try
        {
            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{baseUrl}/requests/day", payload).ConfigureAwait(false);
            sw.Stop();

            elapsedMs = sw.ElapsedMilliseconds;
            statusCode = response.StatusCode;
            success = response.StatusCode == 200;
        }
        catch (Exception ex)
        {
            elapsedMs = 0;
            statusCode = ex.Message.Contains("409", StringComparison.OrdinalIgnoreCase) ? 409 : 0;
            success = false;
        }

        results.Add((elapsedMs, statusCode, success));
        await Task.Delay(random.Next(10, 50)).ConfigureAwait(false);
    }

    return new ConcurrencyJobResult
    {
        UserId = userId,
        RequestNum = results.Count,
        TimeMs = results.Count > 0 ? (long)results.Average(r => r.timeMs) : 0,
        StatusCode = results.FirstOrDefault().statusCode,
        Success = results.Any(r => r.success)
    };
}

static async Task<ConcurrencyStats> TestConcurrency(string api, string url, int users = 10, int requests = 10)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\nProbando {api} con {users} usuarios concurrentes ({requests} peticiones por usuario)...");
    Console.ResetColor();

    await ResetDataMySql().ConfigureAwait(false);

    var startTime = DateTime.Now;
    var tasks = Enumerable.Range(1, users)
        .Select(userId => RunConcurrencyJob(url, requests, userId))
        .ToList();

    var results = await Task.WhenAll(tasks).ConfigureAwait(false);
    var totalTime = (DateTime.Now - startTime).TotalSeconds;

    var successes = results.Count(r => r.Success);
    var conflicts = results.Count(r => r.StatusCode == 409);
    var errors = results.Count(r => !r.Success);
    var avgTime = results.Any() ? results.Average(r => r.TimeMs) : 0;
    var totalRequests = results.Sum(r => r.RequestNum);

    return new ConcurrencyStats
    {
        API = api,
        TotalRequests = totalRequests,
        Successes = successes,
        Conflicts = conflicts,
        Errors = errors,
        AvgTimeMs = Math.Round(avgTime, 2),
        TotalTimeS = Math.Round(totalTime, 2),
        RPS = totalTime > 0 ? Math.Round(totalRequests / totalTime, 2) : 0
    };
}

// Supporting classes

sealed class PerformanceStats
{
    public required string Name { get; init; }
    public required int Count { get; init; }
    public required int Successes { get; init; }
    public required int Errors { get; init; }
    public required double AvgMs { get; init; }
    public required long MinMs { get; init; }
    public required long MaxMs { get; init; }
    public required long TotalMs { get; init; }
}

sealed class ConcurrencyJobResult
{
    public required int UserId { get; init; }
    public required int RequestNum { get; init; }
    public required long TimeMs { get; init; }
    public required int StatusCode { get; init; }
    public required bool Success { get; init; }
}

sealed class ConcurrencyStats
{
    public required string API { get; init; }
    public required int TotalRequests { get; init; }
    public required int Successes { get; init; }
    public required int Conflicts { get; init; }
    public required int Errors { get; init; }
    public required double AvgTimeMs { get; init; }
    public required double TotalTimeS { get; init; }
    public required double RPS { get; init; }
}
