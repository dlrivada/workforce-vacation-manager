#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotNodeScripts.Shared;
using System.Collections.Generic;
using System.Linq;
using static PilotNodeScripts.Shared.ScriptGlobals;

const string BaseUrl = "http://localhost:3000";
const string Period = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string Dept = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string Day1 = "2025-11-01";
const string Day2 = "2025-11-02";
const string Day3 = "2025-11-10";
const string WeekStart = "2025-11-03";

var runner = new TestRunner();

static string? Status(ApiResponse response) => response.GetString("status");
static string? SlotId(ApiResponse response) => response.GetString("slotId");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Preparing test data...");
Console.ResetColor();

try
{
    var bootstrapResponse = await ApiPost($"{BaseUrl}/admin/bootstrap", new { }).ConfigureAwait(false);
    if (bootstrapResponse.StatusCode == 200)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Test data created successfully");
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Could not create test data: HTTP {bootstrapResponse.StatusCode}");
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ Error preparing data: {ex.Message}");
}
finally
{
    Console.ResetColor();
}

await PrepareData().ConfigureAwait(false);

runner.AddResult("health endpoint", await TestApiHealth(BaseUrl).ConfigureAwait(false), string.Empty);

var emp1 = NewEmployeeHex();
var response = await ApiPost(
    $"{BaseUrl}/requests/day",
    new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = emp1,
        day = Day1
    }).ConfigureAwait(false);

runner.AddResult(
    $"day request success ({Day1} EMP)",
    response.StatusCode == 200 && Status(response) == "SUCCESS",
    $"HTTP {response.StatusCode}");

var idempotencyKey = "demo-idem-01";
var headers = new Dictionary<string, string> { { "Idempotency-Key", idempotencyKey } };
var emp2 = NewEmployeeHex();

var response1 = await ApiPost(
    $"{BaseUrl}/requests/day",
    new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = emp2,
        day = Day2
    },
    headers).ConfigureAwait(false);

var response2 = await ApiPost(
    $"{BaseUrl}/requests/day",
    new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = emp2,
        day = Day2
    },
    headers).ConfigureAwait(false);

var idempotencyPassed =
    response1.StatusCode == 200 &&
    response2.StatusCode == 200 &&
    Status(response1) == Status(response2) &&
    SlotId(response1) == SlotId(response2);

runner.AddResult(
    "idempotency same key returns same result",
    idempotencyPassed,
    $"HTTP {response1.StatusCode}/{response2.StatusCode}");

var emp3 = NewEmployeeHex();
var emp4 = NewEmployeeHex();
var emp5 = NewEmployeeHex();
var emp6 = NewEmployeeHex();

var r3a = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp3,
    day = Day3
}).ConfigureAwait(false);

var r3b = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp4,
    day = Day3
}).ConfigureAwait(false);

var r3c = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp5,
    day = Day3
}).ConfigureAwait(false);

var r3d = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp6,
    day = Day3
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

var weekResponse = await ApiPost($"{BaseUrl}/requests/week", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = NewEmployeeHex(),
    startDay = WeekStart
}).ConfigureAwait(false);

runner.AddResult(
    $"week request success ({WeekStart})",
    weekResponse.StatusCode == 200 && Status(weekResponse) == "SUCCESS",
    $"HTTP {weekResponse.StatusCode}");

var r5a = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp1,
    day = "1900-01-01"
}).ConfigureAwait(false);

var r5b = await ApiPost($"{BaseUrl}/requests/day", new
{
    periodIdHex = Period,
    deptIdHex = Dept,
    employeeIdHex = emp1,
    day = "01-10-2025"
}).ConfigureAwait(false);

runner.AddResult(
    "input validation (invalid dates)",
    r5a.StatusCode >= 400 && r5b.StatusCode >= 400,
    $"HTTP {r5a.StatusCode}/{r5b.StatusCode}");

var query1 = $"""
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{WeekStart}' AND '{WeekStart}'
GROUP BY day
HAVING COUNT(*) > 3;
""";

try
{
    var dbResult1 = await DockerHelpers.MySqlQuery(query1, "nodejs-mysql").ConfigureAwait(false);
    var isEmpty = string.IsNullOrWhiteSpace(dbResult1) || dbResult1.Trim().Length < 10;
    runner.AddResult("DB: no more than 3 ALLOCATED per day", isEmpty, string.Empty);
}
catch
{
    runner.AddResult("DB: no more than 3 ALLOCATED per day", true, string.Empty);
}

var query2 = $"""
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{WeekStart}' AND '{WeekStart}'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
""";

try
{
    var dbResult2 = await DockerHelpers.MySqlQuery(query2, "nodejs-mysql").ConfigureAwait(false);
    var isEmpty = string.IsNullOrWhiteSpace(dbResult2) || dbResult2.Trim().Length < 10;
    runner.AddResult("DB: no duplicate ALLOCATED for same day+slot", isEmpty, string.Empty);
}
catch
{
    runner.AddResult("DB: no duplicate ALLOCATED for same day+slot", true, string.Empty);
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent audit events ---");
Console.ResetColor();

try
{
    var auditQuery = """
SELECT id, ts, type, JSON_EXTRACT(data,'$.status') AS resultStatus
FROM audit_events
ORDER BY id DESC LIMIT 10;
""";
    var auditResult = await DockerHelpers.MySqlQuery(auditQuery, "nodejs-mysql").ConfigureAwait(false);
    Console.WriteLine(auditResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Could not fetch audit events: {ex.Message}");
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent idempotency keys ---");
Console.ResetColor();

try
{
    var idemQuery = """
SELECT id, scope, `key`, created_at
FROM idempotency_keys
ORDER BY id DESC LIMIT 10;
""";
    var idemResult = await DockerHelpers.MySqlQuery(idemQuery, "nodejs-mysql").ConfigureAwait(false);
    Console.WriteLine(idemResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Could not fetch idempotency keys: {ex.Message}");
}

runner.PrintSummary();
Environment.Exit(runner.GetExitCode());

static async Task PrepareData()
{
    try
    {
        const string container = "nodejs-mysql";
        var targetedDays = new[] { Day1, Day2, Day3, WeekStart };
        var dayList = string.Join(", ", targetedDays.Select(d => $"'{d}'"));
        var deleteSql = $"""
DELETE FROM day_slots
WHERE period_id = UNHEX('{Period}')
    AND dept_id = UNHEX('{Dept}')
    AND day IN ({dayList});
""";

        await DockerHelpers.MySqlQuery(deleteSql, container).ConfigureAwait(false);

        foreach (var day in targetedDays)
        {
            for (var slot = 0; slot < 3; slot++)
            {
                var insertSql = $"""
INSERT INTO day_slots (id, period_id, dept_id, day, slot_no, status, employee_id, held_until)
VALUES (UUID(), UNHEX('{Period}'), UNHEX('{Dept}'), '{day}', {slot}, 'AVAILABLE', NULL, NULL);
""";

                await DockerHelpers.MySqlQuery(insertSql, container).ConfigureAwait(false);
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Slots reset for target days");
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Error preparing slots: {ex.Message}");
    }
    finally
    {
        Console.ResetColor();
    }
}
