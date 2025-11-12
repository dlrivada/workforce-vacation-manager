#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotoZeroScripts.Shared;
using System.Collections.Generic;
using System.Linq;
using static PilotoZeroScripts.Shared.ScriptGlobals;

var baseUrl = Environment.GetEnvironmentVariable("PILOTO0_BASE_URL") ?? "http://localhost:3001";
var day1 = "2025-11-01";   // basic test (Saturday)
var day2 = "2025-11-02";   // idempotency test (Sunday)
var day3 = "2025-11-10";   // overbooking test (Monday)
var week = "2025-11-03";   // Monday for full week (2025-11-03 to 2025-11-09)

var results = new List<PilotoZeroTestResult>();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Preparando datos para tests...");
Console.ResetColor();

await BootstrapAsync().ConfigureAwait(false);
AddResult("health endpoint", await TestApiHealth(baseUrl).ConfigureAwait(false), string.Empty, expected: true);

var employee = NewEmployeeId();
var dayResponse = await ApiPost($"{baseUrl}/request", new
{
    type = "day",
    employeeId = employee,
    day = day1
}).ConfigureAwait(false);

AddResult($"day request success ({day1})", dayResponse.StatusCode == 200, $"HTTP {dayResponse.StatusCode}", expected: true);

var employee2 = NewEmployeeId();
var day2Response1 = await ApiPost($"{baseUrl}/request", new
{
    type = "day",
    employeeId = employee2,
    day = day2
}).ConfigureAwait(false);

var day2Response2 = await ApiPost($"{baseUrl}/request", new
{
    type = "day",
    employeeId = employee2,
    day = day2
}).ConfigureAwait(false);

var hasIdempotency = day2Response1.StatusCode == 200 &&
                     day2Response2.StatusCode == 200 &&
                     day2Response1.TryGetValue("ok", out var ok1) &&
                     day2Response2.TryGetValue("ok", out var ok2) &&
                     ok1 is bool { } b1 && b1 &&
                     ok2 is bool { } b2 && b2;

AddResult("idempotency protection", hasIdempotency, $"HTTPs {day2Response1.StatusCode}/{day2Response2.StatusCode}", expected: false);

var dayEmployees = Enumerable.Range(0, 4).Select(_ => NewEmployeeId()).ToArray();
var dayResponses = new List<ApiResponse>(4);
foreach (var emp in dayEmployees)
{
    var response = await ApiPost($"{baseUrl}/request", new
    {
        type = "day",
        employeeId = emp,
        day = day3
    }).ConfigureAwait(false);

    dayResponses.Add(response);
}

var hasOverbookProtection = dayResponses.Count == 4 &&
    dayResponses[0].StatusCode == 200 &&
    dayResponses[1].StatusCode == 200 &&
    dayResponses[2].StatusCode == 200 &&
    dayResponses[3].StatusCode == 409;

AddResult("overbooking protection (<=3 per day)", hasOverbookProtection,
    $"HTTPs: {string.Join('/', dayResponses.Select(r => r.StatusCode))}", expected: false);

var weekResponse = await ApiPost($"{baseUrl}/request", new
{
    type = "week",
    employeeId = NewEmployeeId(),
    startDay = week
}).ConfigureAwait(false);

AddResult($"week request success ({week})", weekResponse.StatusCode == 200, $"HTTP {weekResponse.StatusCode}", expected: true);

var invalidDateResponse = await ApiPost($"{baseUrl}/request", new
{
    type = "day",
    employeeId = employee,
    day = "invalid-date"
}).ConfigureAwait(false);

var invalidFormatResponse = await ApiPost($"{baseUrl}/request", new
{
    type = "day",
    employeeId = employee,
    day = "01-10-2025"
}).ConfigureAwait(false);

AddResult("input validation (dates invalid)",
    invalidDateResponse.StatusCode >= 400 && invalidFormatResponse.StatusCode >= 400,
    $"HTTPs {invalidDateResponse.StatusCode}/{invalidFormatResponse.StatusCode}", expected: true);

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Verificaciones de base de datos ---");
Console.ResetColor();

await ShowMongoOverviewAsync().ConfigureAwait(false);
PrintSummary();
Environment.Exit(0);

static string NewEmployeeId() => ScriptGlobals.NewEmployeeObjectId();

async Task BootstrapAsync()
{
    try
    {
        var response = await ApiPost($"{baseUrl}/admin/bootstrap", new { }).ConfigureAwait(false);
        if (response.StatusCode == 200)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ Datos iniciales creados con éxito");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"⚠️ No se pudieron crear datos iniciales: HTTP {response.StatusCode}");
        }
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Error preparando datos: {ex.Message}");
    }
    finally
    {
        Console.ResetColor();
    }
}

async Task ShowMongoOverviewAsync()
{
    var script = @"
db.employees.aggregate([
  { $unwind: '$vacations' },
  { $group: { _id: '$employeeId', count: { $sum: 1 } } },
  { $project: { _id: 0, employeeId: '$_id', count: 1 } }
]).forEach(printjson)
";

    try
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Vacaciones por empleado:");
        Console.ResetColor();

        var output = await DockerHelpers.MongoQuery(script).ConfigureAwait(false);
        Console.WriteLine(string.IsNullOrWhiteSpace(output) ? "(sin datos)" : output.Trim());
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Could not query MongoDB: {ex.Message}");
        Console.ResetColor();
    }
}

void AddResult(string name, bool ok, string detail, bool expected)
{
    var actuallyOk = expected ? ok : !ok;
    results.Add(new PilotoZeroTestResult
    {
        Name = name,
        Passed = actuallyOk,
        Detail = detail,
        Expected = expected
    });

    var status = actuallyOk ? "PASS" : "FAIL";
    var color = actuallyOk ? ConsoleColor.Green : ConsoleColor.Red;
    var suffix = expected ? string.Empty : " (problema conocido)";

    Console.ForegroundColor = color;
    Console.WriteLine($"[{status}] {name}{suffix}");
    Console.ResetColor();

    if (!string.IsNullOrEmpty(detail))
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"      {detail}");
        Console.ResetColor();
    }
}

void PrintSummary()
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("============ RESUMEN ============");
    Console.ResetColor();

    foreach (var result in results)
    {
        var statusText = result.Passed ? "OK" : "FAIL";
        var color = result.Passed ? ConsoleColor.Green : ConsoleColor.Red;
        var suffix = result.Expected ? string.Empty : " (problema conocido)";

        Console.ForegroundColor = color;
        Console.WriteLine($"{result.Name,-50} {statusText}{suffix}");

        if (!string.IsNullOrEmpty(result.Detail))
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"{result.Detail,52}");
        }

        Console.ResetColor();
    }

    var passed = results.Count(r => r.Passed);
    var total = results.Count;

    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"----------------------------------\nPassed {passed}/{total}");
    Console.ResetColor();

    var knownIssues = results.Count(r => !r.Expected);
    if (knownIssues > 0)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"ℹ️  {knownIssues} tests documentan problemas conocidos de piloto-0");
        Console.ResetColor();
    }

    if (passed == total)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ OK");
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("⚠️  Algunos tests fallan (ver problemas conocidos arriba)");
    }

    Console.ResetColor();
}

public sealed class PilotoZeroTestResult
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Detail { get; set; } = string.Empty;
    public bool Expected { get; set; }
}
