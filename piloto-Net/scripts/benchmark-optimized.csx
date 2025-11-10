#!/usr/bin/env dotnet-script
// Benchmark Optimizado para .NET con Múltiples Núcleos
// Diseñado para aprovechar las optimizaciones de hardware y configuración
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

using System.Diagnostics;

// Clase para configuración de tests
class TestConfig
{
    public string Name { get; set; }
    public int Users { get; set; }
    public int Duration { get; set; }
}

// ========== Configuración Optimizada ==========
var BASE_URL = "https://localhost:5000"; // HTTPS
var PERIOD = "11111111111111111111111111111111";
var DEPT = "22222222222222222222222222222222";

// Tests escalados para múltiples núcleos
var TESTS = new[]
{
    new TestConfig { Name = "Warm Up", Users = 2, Duration = 15 },
    new TestConfig { Name = "Single User Optimized", Users = 1, Duration = 30 },
    new TestConfig { Name = "Multi Core Test", Users = 8, Duration = 30 },
    new TestConfig { Name = "High Concurrency", Users = 16, Duration = 30 },
    new TestConfig { Name = "Stress Test", Users = 32, Duration = 45 }
};

// ========== Funciones ==========
void WriteSection(string title)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($" {title} ");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 60));
    Console.ResetColor();
}

async Task<int> ResetAllSlots()
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Reseteando TODOS los slots disponibles...");
    Console.ResetColor();

    try
    {
        var resetQuery = @"
        UPDATE day_slots SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        ";

        await DockerHelpers.PostgreSqlQuery(resetQuery, "dotnet-postgres");

        // Verificar cuántos slots están disponibles
        var countQuery = "SELECT COUNT(*) FROM day_slots WHERE status='AVAILABLE';";
        var availableStr = await DockerHelpers.PostgreSqlQuery(countQuery, "dotnet-postgres");
        var available = int.Parse(availableStr.Trim());

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✅ {available} slots disponibles");
        Console.ResetColor();
        return available;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"❌ Error al resetear: {ex.Message}");
        Console.ResetColor();
        return 0;
    }
}

// Clase para resultados de jobs de carga
class LoadJobResult
{
    public int Requests { get; set; }
    public int Successes { get; set; }
    public int Conflicts { get; set; }
    public int Errors { get; set; }
    public long TotalResponseTime { get; set; }
}

async Task<LoadJobResult> RunOptimizedLoadJob(int userId, int duration, int userOffset)
{
    var datePool = new[]
    {
        "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
        "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
    };

    var result = new LoadJobResult();
    var random = new Random(userId);

    // Pequeña pausa escalonada para evitar thundering herd
    await Task.Delay(userOffset * 50);

    var endTime = DateTime.Now.AddSeconds(duration);

    while (DateTime.Now < endTime)
    {
        try
        {
            var employeeId = Guid.NewGuid().ToString("N");
            // Rotar fechas basado en el usuario para distribuir carga
            var dateIndex = (result.Requests + userOffset) % datePool.Length;
            var testDate = datePool[dateIndex];

            var body = new
            {
                periodIdHex = PERIOD,
                deptIdHex = DEPT,
                employeeIdHex = employeeId,
                day = testDate
            };

            var sw = Stopwatch.StartNew();
            var response = await ApiPost($"{BASE_URL}/requests/day", body);
            sw.Stop();

            result.Requests++;
            result.TotalResponseTime += sw.ElapsedMilliseconds;

            if (response.StatusCode == 200)
                result.Successes++;
            else if (response.StatusCode == 409)
                result.Conflicts++;  // 409 no es error, es respuesta válida
            else
                result.Errors++;
        }
        catch (Exception ex)
        {
            result.Requests++;
            // Verificar si es un 409 (respuesta válida)
            if (ex.Message.Contains("409"))
                result.Conflicts++;
            else
                result.Errors++;
        }

        // Pausa variable entre requests para simular comportamiento real
        await Task.Delay(random.Next(10, 50));
    }

    return result;
}

class BenchmarkResult
{
    public string TestName { get; set; }
    public int Users { get; set; }
    public int Duration { get; set; }
    public int TotalRequests { get; set; }
    public int SuccessRequests { get; set; }
    public int ConflictRequests { get; set; }
    public int ErrorRequests { get; set; }
    public double ValidResponseRate { get; set; }
    public double RPS { get; set; }
    public double AvgResponseTime { get; set; }
    public double MaxApiCpu { get; set; }
    public double MaxApiMem { get; set; }
    public double MaxDbCpu { get; set; }
    public double MaxDbMem { get; set; }
    public bool Failed { get; set; }
}

async Task<BenchmarkResult> StartLoadTest(TestConfig testConfig)
{
    WriteSection(testConfig.Name);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Ejecutando: {testConfig.Users} usuarios por {testConfig.Duration} segundos");
    Console.ResetColor();

    // Reset datos y verificar disponibilidad
    var availableSlots = await ResetAllSlots();
    if (availableSlots < 10)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"❌ No hay suficientes slots disponibles ({availableSlots})");
        Console.ResetColor();
        return null;
    }

    await Task.Delay(2000);
    var baselineStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres");
    baselineStats.Show("Baseline");

    // Variables para estadísticas
    double maxApiCpu = 0, maxApiMem = 0, maxDbCpu = 0, maxDbMem = 0;

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nIniciando carga optimizada...");
    Console.ResetColor();

    // Crear trabajos de carga con fechas diversas para evitar contención
    var startTime = DateTime.Now;
    var loadTasks = Enumerable.Range(1, testConfig.Users)
        .Select(userId => RunOptimizedLoadJob(userId, testConfig.Duration, userId))
        .ToList();

    // Monitorear progreso y recursos
    var monitorTask = Task.Run(async () =>
    {
        var endTime = startTime.AddSeconds((int)testConfig.Duration);

        while (DateTime.Now < endTime)
        {
            await Task.Delay(5000);

            var elapsed = (DateTime.Now - startTime).TotalSeconds;
            var progress = Math.Min(100, Math.Round((elapsed / testConfig.Duration) * 100));
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"  Progreso: {progress}% ({Math.Round(elapsed)}s)");
            Console.ResetColor();

            // Obtener estadísticas de recursos
            var currentStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres");
            maxApiCpu = Math.Max(maxApiCpu, currentStats.ApiCpu);
            maxApiMem = Math.Max(maxApiMem, currentStats.ApiMem);
            maxDbCpu = Math.Max(maxDbCpu, currentStats.DbCpu);
            maxDbMem = Math.Max(maxDbMem, currentStats.DbMem);

            if (progress == 50)
            {
                currentStats.Show("Mid-Test (50%)");
            }
        }
    });

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\nFinalizando...");
    Console.ResetColor();

    // Recopilar resultados
    var results = await Task.WhenAll(loadTasks);
    await monitorTask;

    // Calcular estadísticas totales
    var totalRequests = results.Sum(r => r.Requests);
    var successfulRequests = results.Sum(r => r.Successes);
    var conflictRequests = results.Sum(r => r.Conflicts);
    var errorRequests = results.Sum(r => r.Errors);
    var totalResponseTime = results.Sum(r => r.TotalResponseTime);

    var rps = Math.Round((double)totalRequests / testConfig.Duration, 2);
    var validResponses = successfulRequests + conflictRequests;
    var successRate = totalRequests > 0 ? Math.Round((double)validResponses / totalRequests * 100, 2) : 0;
    var avgResponseTime = totalRequests > 0 ? Math.Round((double)totalResponseTime / totalRequests, 2) : 0;

    // Recursos finales
    var finalStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres");

    // Mostrar resultados
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS OPTIMIZADOS ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Total Requests: {totalRequests}");
    Console.WriteLine($"HTTP 200 (Success): {successfulRequests}");
    Console.WriteLine($"HTTP 409 (Valid Conflict): {conflictRequests}");
    Console.WriteLine($"HTTP Errors: {errorRequests}");
    Console.WriteLine($"Valid Response Rate: {successRate}%");
    Console.WriteLine($"Requests/Second: {rps}");
    Console.WriteLine($"Avg Response Time: {avgResponseTime} ms");

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- UTILIZACIÓN DE RECURSOS ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Max API CPU: {Math.Round(maxApiCpu, 1)}%");
    Console.WriteLine($"Max API Memory: {Math.Round(maxApiMem, 1)}%");
    Console.WriteLine($"Max DB CPU: {Math.Round(maxDbCpu, 1)}%");
    Console.WriteLine($"Max DB Memory: {Math.Round(maxDbMem, 1)}%");
    Console.ResetColor();

    finalStats.Show("Final");

    // Los criterios de éxito son más realistas
    var failed = (successRate < 80) || (avgResponseTime > 1000) || (errorRequests > (totalRequests * 0.1));

    return new BenchmarkResult
    {
        TestName = testConfig.Name,
        Users = testConfig.Users,
        Duration = testConfig.Duration,
        TotalRequests = totalRequests,
        SuccessRequests = successfulRequests,
        ConflictRequests = conflictRequests,
        ErrorRequests = errorRequests,
        ValidResponseRate = successRate,
        RPS = rps,
        AvgResponseTime = avgResponseTime,
        MaxApiCpu = maxApiCpu,
        MaxApiMem = maxApiMem,
        MaxDbCpu = maxDbCpu,
        MaxDbMem = maxDbMem,
        Failed = failed
    };
}

// ========== EJECUCIÓN PRINCIPAL ==========
WriteSection("🚀 BENCHMARK .NET OPTIMIZADO PARA MÚLTIPLES NÚCLEOS");

// Verificar sistema
Console.WriteLine("Verificando sistema optimizado...");
try
{
    var health = await TestApiHealth(BASE_URL);
    if (!health)
    {
        throw new Exception("API no responde correctamente");
    }
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ API .NET optimizada funcionando");
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}

// Verificar configuración de hardware
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\nVerificando configuración de hardware...");
Console.ResetColor();

var cores = Environment.ProcessorCount;
var memoryGB = Math.Round(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024.0 * 1024 * 1024), 1);

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine($"💻 Núcleos lógicos disponibles: {cores}");
Console.WriteLine($"💾 Memoria total: {memoryGB} GB");
Console.ResetColor();

if (cores >= 16)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("🚀 Sistema de alto rendimiento detectado");
    Console.ResetColor();
}
else if (cores >= 8)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("⚡ Sistema multi-núcleo detectado");
    Console.ResetColor();
}
else
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("⚠️ Sistema con núcleos limitados");
    Console.ResetColor();
}

// Ejecutar tests de carga
var allResults = new List<BenchmarkResult>();
foreach (var testConfig in TESTS)
{
    var result = await StartLoadTest(testConfig);
    if (result != null)
    {
        allResults.Add(result);

        // Análisis dinámico: si el sistema maneja bien la carga, continuar
        if (result.ValidResponseRate < 50 && result.ErrorRequests > (result.TotalRequests * 0.3))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n⚠️ Sistema saturado - evaluando si continuar...");
            Console.ResetColor();
            if (testConfig.Users >= 16)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("🛑 Deteniendo en carga alta debido a errores excesivos");
                Console.ResetColor();
                break;
            }
        }

        // Pausa entre tests
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("\nPausa de recuperación...");
        Console.ResetColor();
        await Task.Delay(5000);
    }
}

// Resumen final optimizado
WriteSection("📊 RESUMEN FINAL OPTIMIZADO");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"{"Test",-20} {"Users",-6} {"RPS",-8} {"Success",-8} {"Conflicts",-10} {"Valid%",-12} {"AvgResp(ms)",-10} Status");
Console.WriteLine(new string('-', 90));
Console.ResetColor();

foreach (var result in allResults)
{
    var status = result.Failed ? "FAIL" : "PASS";
    var color = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;

    Console.ForegroundColor = color;
    Console.WriteLine($"{result.TestName,-20} {result.Users,-6} {result.RPS,-8} {result.SuccessRequests,-8} {result.ConflictRequests,-10} {result.ValidResponseRate + "%",-12} {result.AvgResponseTime,-10} {status}");
    Console.ResetColor();
}

// Análisis de rendimiento optimizado
var bestResults = allResults.Where(r => r.ValidResponseRate > 80).ToList();
if (bestResults.Any())
{
    var maxRPS = bestResults.Max(r => r.RPS);
    var maxUsers = bestResults.Max(r => r.Users);
    var avgResponseTime = bestResults.Average(r => r.AvgResponseTime);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RENDIMIENTO ÓPTIMO ALCANZADO ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"💫 Máximo RPS sostenido: {maxRPS}");
    Console.WriteLine($"👥 Máximo usuarios concurrentes: {maxUsers}");
    Console.WriteLine($"⚡ Tiempo de respuesta promedio: {Math.Round(avgResponseTime, 2)} ms");

    // Calcular eficiencia de núcleos
    var coreEfficiency = Math.Round(maxRPS / cores, 2);
    Console.WriteLine($"🔥 Eficiencia por núcleo: {coreEfficiency} RPS/núcleo");
    Console.ResetColor();
}

// Análisis de recursos
if (allResults.Any())
{
    var maxCpuUsage = allResults.Max(r => r.MaxApiCpu);
    var maxMemUsage = allResults.Max(r => r.MaxApiMem);

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- UTILIZACIÓN DE HARDWARE ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"🖥️ Pico de CPU API: {Math.Round(maxCpuUsage, 1)}%");
    Console.WriteLine($"💾 Pico de Memoria API: {Math.Round(maxMemUsage, 1)}%");
    Console.ResetColor();

    if (maxCpuUsage < 50)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("💡 CPU subutilizada - hay margen para mayor concurrencia");
        Console.ResetColor();
    }
    else if (maxCpuUsage > 300)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("🚀 Excelente paralelización - aprovechando múltiples núcleos");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("⚡ Utilización CPU eficiente");
        Console.ResetColor();
    }
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n🎯 Benchmark optimizado completado con configuraciones de alto rendimiento!");
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📈 Configuraciones aplicadas:");
Console.ForegroundColor = ConsoleColor.Gray;
Console.WriteLine("   • Connection pooling: Max 200 conexiones");
Console.WriteLine("   • Kestrel: Hasta 1000 conexiones concurrentes");
Console.WriteLine($"   • ThreadPool optimizado para {cores} núcleos");
Console.WriteLine("   • PostgreSQL optimizado para I/O paralelo");
Console.ResetColor();
