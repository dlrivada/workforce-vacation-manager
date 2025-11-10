#!/usr/bin/env dotnet-script
// Benchmark simplificado pero efectivo del piloto .NET
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

using System.Diagnostics;
using System.Text.Json;

// ========== Configuración ==========
var BASE_URL = "https://localhost:5000"; // Puerto 5000 HTTPS para la versión .NET
var PERIOD = "11111111111111111111111111111111";
var DEPT = "22222222222222222222222222222222";

// Clase para configuración de tests
class TestConfig
{
    public string Name { get; set; }
    public int Users { get; set; }
    public int Duration { get; set; }
}

// Configuración de pruebas
var TESTS = new[]
{
    new TestConfig { Name = "Single User", Users = 1, Duration = 30 },
    new TestConfig { Name = "Light Load", Users = 3, Duration = 45 },
    new TestConfig { Name = "Medium Load", Users = 8, Duration = 60 },
    new TestConfig { Name = "Heavy Load", Users = 15, Duration = 60 },
    new TestConfig { Name = "Stress Test", Users = 25, Duration = 90 }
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

async Task<ApiResponse> TestSingleRequest()
{
    var employeeId = Guid.NewGuid().ToString("N");
    var testDate = "2023-01-01";

    var body = new
    {
        periodIdHex = PERIOD,
        deptIdHex = DEPT,
        employeeIdHex = employeeId,
        day = testDate
    };

    return await ApiPost($"{BASE_URL}/requests/day", body);
}

async Task ResetData()
{
    Console.WriteLine("\nReseteando datos...");
    try
    {
        var query = @"
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        ";

        await DockerHelpers.PostgreSqlQuery(query, "dotnet-postgres");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Datos reseteados correctamente");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Error al resetear datos: {ex.Message}");
        Console.ResetColor();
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

async Task<LoadJobResult> RunLoadJob(int userId, int duration)
{
    var datePool = new[]
    {
        "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
        "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
    };

    var result = new LoadJobResult();
    var endTime = DateTime.Now.AddSeconds(duration);
    var random = new Random(userId);

    while (DateTime.Now < endTime)
    {
        try
        {
            var employeeId = Guid.NewGuid().ToString("N");
            var dateIndex = result.Requests % datePool.Length;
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

            if (response.StatusCode == 200) result.Successes++;
            else if (response.StatusCode == 409) result.Conflicts++;
            else result.Errors++;
        }
        catch
        {
            result.Requests++;
            result.Errors++;
        }

        // Pausa entre requests
        await Task.Delay(random.Next(20, 100));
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
    public double SuccessRate { get; set; }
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

    // Reset datos
    await ResetData();

    await Task.Delay(2000);
    var baselineStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres");
    baselineStats.Show("Baseline");

    // Variables para estadísticas
    double maxApiCpu = 0, maxApiMem = 0, maxDbCpu = 0, maxDbMem = 0;

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nIniciando carga...");
    Console.ResetColor();

    // Crear trabajos de carga
    var startTime = DateTime.Now;
    var loadTasks = Enumerable.Range(1, testConfig.Users)
        .Select(userId => RunLoadJob(userId, testConfig.Duration))
        .ToList();

    // Monitorear progreso y recursos
    var monitorTask = Task.Run(async () =>
    {
        var endTime = startTime.AddSeconds((int)testConfig.Duration);

        while (DateTime.Now < endTime)
        {
            await Task.Delay(10000);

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

            if (progress % 50 == 0)
            {
                currentStats.Show($"Current ({progress}%)");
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
    var successRate = totalRequests > 0 ? Math.Round((double)successfulRequests / totalRequests * 100, 2) : 0;
    var avgResponseTime = totalRequests > 0 ? Math.Round((double)totalResponseTime / totalRequests, 2) : 0;

    // Recursos finales
    var finalStats = await ResourceStats.GetStats("dotnet-api", "dotnet-postgres");

    // Mostrar resultados
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- RESULTADOS ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Total Requests: {totalRequests}");
    Console.WriteLine($"HTTP 200 (Success): {successfulRequests}");
    Console.WriteLine($"HTTP 409 (Conflict): {conflictRequests}");
    Console.WriteLine($"HTTP Errors: {errorRequests}");
    Console.WriteLine($"Success Rate: {successRate}%");
    Console.WriteLine($"Requests/Second: {rps}");
    Console.WriteLine($"Avg Response Time: {avgResponseTime} ms");

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- PICOS DE RECURSOS ---");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"Max API CPU: {Math.Round(maxApiCpu, 1)}%");
    Console.WriteLine($"Max API Memory: {Math.Round(maxApiMem, 1)}%");
    Console.WriteLine($"Max DB CPU: {Math.Round(maxDbCpu, 1)}%");
    Console.WriteLine($"Max DB Memory: {Math.Round(maxDbMem, 1)}%");
    Console.ResetColor();

    finalStats.Show("Final");

    // Determinar si pasó o falló
    var failed = (successRate < 30) || (avgResponseTime > 2000) || (maxApiCpu > 85) || (maxDbCpu > 85);

    return new BenchmarkResult
    {
        TestName = testConfig.Name,
        Users = testConfig.Users,
        Duration = testConfig.Duration,
        TotalRequests = totalRequests,
        SuccessRequests = successfulRequests,
        ConflictRequests = conflictRequests,
        ErrorRequests = errorRequests,
        SuccessRate = successRate,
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
WriteSection("🚀 BENCHMARK DEL PILOTO .NET DE VACACIONES");

// Verificar sistema
Console.WriteLine("Verificando sistema...");
try
{
    var health = await TestApiHealth(BASE_URL);
    if (!health)
    {
        throw new Exception("API no responde correctamente");
    }
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Sistema OK");
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}

// Test individual
Console.WriteLine("\nTest de respuesta individual...");
var singleTest = await TestSingleRequest();
if (singleTest.StatusCode == 200)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"✅ Respuesta individual: {singleTest.ResponseTime} ms (HTTP {singleTest.StatusCode})");
    Console.ResetColor();
}
else
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error en respuesta individual: HTTP {singleTest.StatusCode}");
    Console.ResetColor();
}

// Ejecutar tests de carga
var allResults = new List<BenchmarkResult>();
foreach (var testConfig in TESTS)
{
    var result = await StartLoadTest(testConfig);
    allResults.Add(result);

    // Si falló gravemente, detener
    if (result.Failed && result.SuccessRate < 10)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("\n⚠️ Sistema saturado - deteniendo tests");
        Console.ResetColor();
        break;
    }

    // Pausa entre tests
    Console.WriteLine("\nPausa de recuperación...");
    await Task.Delay(15000);
}

// Resumen final
WriteSection("📊 RESUMEN FINAL");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"{"Test",-15} {"Users",-6} {"RPS",-8} {"Success",-8} {"Conflicts",-8} {"AvgResp(ms)",-12} Status");
Console.WriteLine(new string('-', 70));
Console.ResetColor();

foreach (var result in allResults)
{
    var status = result.Failed ? "FAIL" : "PASS";
    var color = result.Failed ? ConsoleColor.Red : ConsoleColor.Green;

    Console.ForegroundColor = color;
    Console.WriteLine($"{result.TestName,-15} {result.Users,-6} {result.RPS,-8} {result.SuccessRequests,-8} {result.ConflictRequests,-8} {result.AvgResponseTime,-12} {status}");
    Console.ResetColor();
}

// Análisis de límites
var passedTests = allResults.Where(r => !r.Failed).ToList();
if (passedTests.Any())
{
    var maxUsers = passedTests.Max(r => r.Users);
    var maxRPS = passedTests.Max(r => r.RPS);
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- LÍMITES DEL SISTEMA ---");
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Máximo usuarios concurrentes: {maxUsers}");
    Console.WriteLine($"Máximo RPS sostenido: {maxRPS}");
    Console.ResetColor();
}

var failedTests = allResults.Where(r => r.Failed).ToList();
if (failedTests.Any())
{
    var failPoint = failedTests.Min(r => r.Users);
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Punto de falla: {failPoint} usuarios");
    Console.ResetColor();
}

// Identificar cuellos de botella
if (allResults.Any())
{
    var lastResult = allResults.Last();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("\n--- ANÁLISIS DE CUELLOS DE BOTELLA ---");
    Console.ResetColor();

    var bottlenecks = new List<string>();
    if (lastResult.MaxApiCpu > 70) bottlenecks.Add($"API CPU ({lastResult.MaxApiCpu}%)");
    if (lastResult.MaxDbCpu > 70) bottlenecks.Add($"Database CPU ({lastResult.MaxDbCpu}%)");
    if (lastResult.MaxApiMem > 70) bottlenecks.Add($"API Memory ({lastResult.MaxApiMem}%)");
    if (lastResult.MaxDbMem > 70) bottlenecks.Add($"Database Memory ({lastResult.MaxDbMem}%)");
    if (lastResult.AvgResponseTime > 1000) bottlenecks.Add($"Response Time ({lastResult.AvgResponseTime}ms)");

    if (bottlenecks.Any())
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Cuellos de botella detectados: {string.Join(", ", bottlenecks)}");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("No se detectaron cuellos de botella claros");
        Console.ResetColor();
    }
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n🎯 Benchmark completado. Datos disponibles para análisis de optimización.");
Console.ResetColor();
