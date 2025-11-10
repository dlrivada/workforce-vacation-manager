#!/usr/bin/env dotnet-script
// Script para ejecutar pruebas comparativas entre las versiones Node.js y .NET
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

using System.Diagnostics;

// ========== Configuración ==========
var NODE_URL = "http://localhost:3000";  // API Node.js
var NET_URL = "https://localhost:5000";  // API .NET (HTTPS)

// ========== Funciones ==========
void WriteHeader(string title)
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

async Task<bool> TestEndpoint(string name, string url)
{
    Console.Write($"Verificando disponibilidad de {name}... ");

    try
    {
        var response = await ApiGet($"{url}/health");
        if (response.StatusCode == 200)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("OK");
            Console.ResetColor();
            return true;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error (HTTP {response.StatusCode})");
            Console.ResetColor();
            return false;
        }
    }
    catch
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error de conexión");
        Console.ResetColor();
        return false;
    }
}

class PerformanceStats
{
    public string Name { get; set; }
    public int Count { get; set; }
    public int Successes { get; set; }
    public int Errors { get; set; }
    public double AvgMs { get; set; }
    public long MinMs { get; set; }
    public long MaxMs { get; set; }
    public long TotalMs { get; set; }
}

async Task<PerformanceStats> MeasurePerformance(string name, string url, int count = 100)
{
    var times = new List<long>();
    var successes = 0;
    var errors = 0;

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\nRealizando {count} llamadas a {name}...");
    Console.ResetColor();

    for (int i = 1; i <= count; i++)
    {
        var empId = Guid.NewGuid().ToString("N");
        var day = DateTime.Now.AddDays((i % 30) + 1).ToString("yyyy-MM-dd");
        var payload = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = empId,
            day = day
        };

        try
        {
            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{url}/requests/day", payload);
            sw.Stop();

            times.Add(sw.ElapsedMilliseconds);
            successes++;

            // Mostrar progreso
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

    // Calcular estadísticas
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

async Task<bool> ResetDataMySQL()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nReseteando datos de prueba (MySQL)...");
    Console.ResetColor();

    try
    {
        var query = @"
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        ";

        await DockerHelpers.MySqlQuery(query, "nodejs-mysql");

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

class ConcurrencyJobResult
{
    public int UserId { get; set; }
    public int RequestNum { get; set; }
    public long TimeMs { get; set; }
    public int StatusCode { get; set; }
    public bool Success { get; set; }
}

async Task<ConcurrencyJobResult> RunConcurrencyJob(string baseUrl, int numRequests, int userId)
{
    var results = new List<(long timeMs, int statusCode, bool success)>();

    for (int i = 1; i <= numRequests; i++)
    {
        var empId = Guid.NewGuid().ToString("N");
        var day = "2025-12-25"; // Usar el mismo día para todas las peticiones para forzar concurrencia

        var payload = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = empId,
            day = day
        };

        long elapsedMs;
        int statusCode;
        bool success;

        try
        {
            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{baseUrl}/requests/day", payload);
            sw.Stop();

            elapsedMs = sw.ElapsedMilliseconds;
            statusCode = response.StatusCode;
            success = true;
        }
        catch (Exception ex)
        {
            elapsedMs = 0;
            statusCode = ex.Message.Contains("409") ? 409 : 0;
            success = false;
        }

        results.Add((elapsedMs, statusCode, success));

        // Pequeña pausa aleatoria
        await Task.Delay(new Random().Next(10, 50));
    }

    // Retornar resumen
    return new ConcurrencyJobResult
    {
        UserId = userId,
        RequestNum = results.Count,
        TimeMs = (long)results.Average(r => r.timeMs),
        StatusCode = results.First().statusCode,
        Success = results.Any(r => r.success)
    };
}

class ConcurrencyStats
{
    public string API { get; set; }
    public int TotalRequests { get; set; }
    public int Successes { get; set; }
    public int Conflicts { get; set; }
    public int Errors { get; set; }
    public double AvgTimeMs { get; set; }
    public double TotalTimeS { get; set; }
    public double RPS { get; set; }
}

async Task<ConcurrencyStats> TestConcurrency(string api, string url, int users = 10, int requests = 10)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\nProbando {api} con {users} usuarios concurrentes ({requests} peticiones por usuario)...");
    Console.ResetColor();

    await ResetDataMySQL();

    var startTime = DateTime.Now;

    // Ejecutar trabajos concurrentes
    var tasks = Enumerable.Range(1, users)
        .Select(userId => RunConcurrencyJob(url, requests, userId))
        .ToList();

    var results = await Task.WhenAll(tasks);
    var endTime = DateTime.Now;
    var totalTime = (endTime - startTime).TotalSeconds;

    // Calcular estadísticas
    var successes = results.Count(r => r.Success);
    var conflicts = 0; // Need to track 409s separately
    var errors = results.Count(r => !r.Success);
    var avgTime = results.Average(r => r.TimeMs);

    return new ConcurrencyStats
    {
        API = api,
        TotalRequests = results.Sum(r => r.RequestNum),
        Successes = successes,
        Conflicts = conflicts,
        Errors = errors,
        AvgTimeMs = Math.Round(avgTime, 2),
        TotalTimeS = Math.Round(totalTime, 2),
        RPS = Math.Round(results.Sum(r => r.RequestNum) / totalTime, 2)
    };
}

// ========== Ejecución Principal ==========
WriteHeader("Comparativa de Rendimiento: Node.js vs .NET");

// Verificar disponibilidad de APIs
var nodeAvailable = await TestEndpoint("Node.js API", NODE_URL);
var netAvailable = await TestEndpoint(".NET API", NET_URL);

if (!nodeAvailable || !netAvailable)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("\n❌ Las dos APIs deben estar disponibles para ejecutar las pruebas comparativas");
    Console.ResetColor();
    Environment.Exit(1);
}

// Resetear datos para pruebas limpias
await ResetDataMySQL();

// Prueba 1: Medida de rendimiento secuencial
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n=== Prueba de Rendimiento Secuencial ===");
Console.ResetColor();

var nodeStats = await MeasurePerformance("Node.js", NODE_URL, 100);
var netStats = await MeasurePerformance(".NET", NET_URL, 100);

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Resultados de Rendimiento ===");
Console.ResetColor();

// Crear tabla de comparación
Console.WriteLine($"{"API",-10} {"Resp. Promedio",-15} {"Min",-10} {"Max",-10} {"Éxito"}");
Console.WriteLine(new string('-', 60));
Console.WriteLine($"{nodeStats.Name,-10} {nodeStats.AvgMs + " ms",-15} {nodeStats.MinMs + " ms",-10} {nodeStats.MaxMs + " ms",-10} {nodeStats.Successes}/{nodeStats.Count}");
Console.WriteLine($"{netStats.Name,-10} {netStats.AvgMs + " ms",-15} {netStats.MinMs + " ms",-10} {netStats.MaxMs + " ms",-10} {netStats.Successes}/{netStats.Count}");

// Calcular mejora/degradación
var percentDiff = Math.Round(((nodeStats.AvgMs - netStats.AvgMs) / nodeStats.AvgMs) * 100, 1);
if (percentDiff > 0)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"\n➡️ .NET es {percentDiff}% más rápido que Node.js");
    Console.ResetColor();
}
else if (percentDiff < 0)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\n➡️ .NET es {Math.Abs(percentDiff)}% más lento que Node.js");
    Console.ResetColor();
}
else
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("\n➡️ Rendimiento similar entre ambas implementaciones");
    Console.ResetColor();
}

// Prueba 2: Prueba de concurrencia
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n=== Prueba de Concurrencia (10 usuarios simultáneos) ===");
Console.ResetColor();

var nodeConcurrency = await TestConcurrency("Node.js", NODE_URL, 10, 10);
var netConcurrency = await TestConcurrency(".NET", NET_URL, 10, 10);

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Resultados de Concurrencia ===");
Console.ResetColor();

Console.WriteLine($"{"API",-10} {"RPS",-8} {"Tiempo Medio",-15} {"Exitosas",-10} {"Conflictos",-12} {"Errores"}");
Console.WriteLine(new string('-', 70));
Console.WriteLine($"{nodeConcurrency.API,-10} {nodeConcurrency.RPS,-8} {nodeConcurrency.AvgTimeMs + " ms",-15} {nodeConcurrency.Successes,-10} {nodeConcurrency.Conflicts,-12} {nodeConcurrency.Errors}");
Console.WriteLine($"{netConcurrency.API,-10} {netConcurrency.RPS,-8} {netConcurrency.AvgTimeMs + " ms",-15} {netConcurrency.Successes,-10} {netConcurrency.Conflicts,-12} {netConcurrency.Errors}");

// Resumen final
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
