#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Collections.Generic;

using static PilotScripts.Shared.ScriptGlobals;

var config = new
{
    BaseUrl = "https://localhost:5000",
    PeriodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    DeptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    Day1 = "2025-11-01",
    Day2 = "2025-11-02",
    Day3 = "2025-11-10",
    WeekStart = "2025-11-03"
};

var runner = new TestRunner();

static string? Status(ApiResponse response) => response.GetString("status");
static string? Day(ApiResponse response) => response.GetString("day");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Preparing test data...");
Console.ResetColor();

try
{
    var bootstrapResponse = await ApiPost($"{config.BaseUrl}/admin/bootstrap", new { });
    if (bootstrapResponse.StatusCode == 200)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Test data created successfully");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Could not create test data: HTTP {bootstrapResponse.StatusCode}");
        Console.ResetColor();
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ Error preparing data: {ex.Message}");
    Console.ResetColor();
}

var healthPassed = await TestApiHealth(config.BaseUrl).ConfigureAwait(false);
runner.AddResult("health endpoint", healthPassed, string.Empty);

var emp1 = NewEmployeeHex();
var response = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp1,
        day = config.Day1
    }).ConfigureAwait(false);

runner.AddResult(
    $"day request success ({config.Day1} EMP)",
    response.StatusCode == 200 && Status(response) == "SUCCESS",
    $"HTTP {response.StatusCode}");

var idempotencyKey = "demo-idem-01";
var headers = new Dictionary<string, string> { { "Idempotency-Key", idempotencyKey } };
var emp2 = NewEmployeeHex();

var response1 = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp2,
        day = config.Day2
    },
    headers).ConfigureAwait(false);

var response2 = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp2,
        day = config.Day2
    },
    headers).ConfigureAwait(false);

var idempotencyPassed =
    response1.StatusCode == 200 &&
    response2.StatusCode == 200 &&
    Status(response1) == Status(response2) &&
    Day(response1) == Day(response2);

runner.AddResult(
    "idempotency same key returns same result",
    idempotencyPassed,
    $"HTTP {response1.StatusCode}/{response2.StatusCode}");

var emp3 = NewEmployeeHex();
var emp4 = NewEmployeeHex();
var emp5 = NewEmployeeHex();
var emp6 = NewEmployeeHex();

var r3a = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp3,
    day = config.Day3
}).ConfigureAwait(false);

var r3b = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp4,
    day = config.Day3
}).ConfigureAwait(false);

var r3c = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp5,
    day = config.Day3
}).ConfigureAwait(false);

var r3d = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp6,
    day = config.Day3
}).ConfigureAwait(false);

var overbookingPassed =
    r3a.StatusCode == 200 &&
    r3b.StatusCode == 200 &&
    r3c.StatusCode == 200 &&
    r3d.StatusCode == 409;

runner.AddResult(
    "overbooking protection (<=3 per day)",
    overbookingPassed,
    $"HTTP: {r3a.StatusCode}/{r3b.StatusCode}/{r3c.StatusCode}/{r3d.StatusCode}");

var weekResponse = await ApiPost($"{config.BaseUrl}/requests/week", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = NewEmployeeHex(),
    startDay = config.WeekStart
}).ConfigureAwait(false);

runner.AddResult(
    $"week request success ({config.WeekStart})",
    weekResponse.StatusCode == 200 && Status(weekResponse) == "SUCCESS",
    $"HTTP {weekResponse.StatusCode}");

var r5a = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp1,
    day = "1900-01-01"
}).ConfigureAwait(false);

var r5b = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp1,
    day = "01-10-2025"
}).ConfigureAwait(false);

runner.AddResult(
    "input validation (invalid dates)",
    r5a.StatusCode >= 400 && r5b.StatusCode >= 400,
    $"HTTP {r5a.StatusCode}/{r5b.StatusCode}");

var query1 = $"""
SELECT day, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{config.WeekStart}' AND '{config.WeekStart}'
GROUP BY day
HAVING COUNT(*) > 3;
""";

try
{
    var dbResult1 = await DockerHelpers.PostgreSqlQuery(query1).ConfigureAwait(false);
    runner.AddResult(
        "DB: no more than 3 ALLOCATED per day",
        string.IsNullOrWhiteSpace(dbResult1),
        string.Empty);
}
catch (Exception ex)
{
    runner.AddResult(
        "DB: no more than 3 ALLOCATED per day",
        false,
        $"Error: {ex.Message}");
}

var query2 = $"""
SELECT day, slot_no, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{config.WeekStart}' AND '{config.WeekStart}'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
""";

try
{
    var dbResult2 = await DockerHelpers.PostgreSqlQuery(query2).ConfigureAwait(false);
    runner.AddResult(
        "DB: no duplicate ALLOCATED for same day+slot",
        string.IsNullOrWhiteSpace(dbResult2),
        string.Empty);
}
catch (Exception ex)
{
    runner.AddResult(
        "DB: no duplicate ALLOCATED for same day+slot",
        false,
        $"Error: {ex.Message}");
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent audit events ---");
Console.ResetColor();

try
{
    var auditQuery = """
    SELECT id, created_at, type, data AS details
    FROM audit_events
    ORDER BY id DESC LIMIT 10;
    """;
    var auditResult = await DockerHelpers.PostgreSqlQuery(auditQuery).ConfigureAwait(false);
    Console.WriteLine(auditResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Error querying audit events: {ex.Message}");
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent idempotency keys ---");
Console.ResetColor();

try
{
    var idempQuery = """
    SELECT id, scope, key, created_at
    FROM idempotency_keys
    ORDER BY id DESC LIMIT 10;
    """;
    var idempResult = await DockerHelpers.PostgreSqlQuery(idempQuery).ConfigureAwait(false);
    Console.WriteLine(idempResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Error querying idempotency keys: {ex.Message}");
}

runner.PrintSummary();
Environment.Exit(runner.GetExitCode());
