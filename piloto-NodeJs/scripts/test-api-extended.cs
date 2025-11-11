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
const string PeriodHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string DeptHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string WeekStart = "2025-10-06";
const int NumDays = 7;
const int ConcurrencyAttemptsPerDay = 10;

var runner = new TestRunner();

static string? Status(ApiResponse response) => response.GetString("status");
static string? SlotId(ApiResponse response) => response.GetString("slotId");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("Preparing slots for extended API tests...");
Console.ResetColor();

var targetDays = await PrepareSlots().ConfigureAwait(false);

runner.AddResult("health endpoint", await TestApiHealth(BaseUrl).ConfigureAwait(false), string.Empty);

await RunBasicDayRequest().ConfigureAwait(false);
await RunIdempotencyTest().ConfigureAwait(false);
await RunConcurrencyChecks(targetDays).ConfigureAwait(false);
await RunDatabaseChecks(targetDays).ConfigureAwait(false);

runner.PrintSummary();
Environment.Exit(runner.GetExitCode());

async Task<List<string>> PrepareSlots()
{
    try
    {
        var startDate = DateTime.ParseExact(WeekStart, "yyyy-MM-dd", null);
        var days = Enumerable.Range(0, NumDays)
            .Select(i => startDate.AddDays(i).ToString("yyyy-MM-dd"))
            .ToList();

        var firstDay = days.First();
        var lastDay = days.Last();
        var deleteSql = $"""
DELETE FROM day_slots
WHERE period_id = UNHEX('{PeriodHex}')
  AND dept_id = UNHEX('{DeptHex}')
  AND day BETWEEN '{firstDay}' AND '{lastDay}';
""";
        await DockerHelpers.MySqlQuery(deleteSql, "nodejs-mysql").ConfigureAwait(false);

        const string clearAuxTables = """
DELETE FROM idempotency_keys;
DELETE FROM audit_events;
""";
        await DockerHelpers.MySqlQuery(clearAuxTables, "nodejs-mysql").ConfigureAwait(false);

        foreach (var day in days)
        {
            for (var slot = 0; slot < 3; slot++)
            {
                var insertSql = $"""
INSERT INTO day_slots (id, period_id, dept_id, day, slot_no, status, employee_id, held_until)
VALUES (UUID(), UNHEX('{PeriodHex}'), UNHEX('{DeptHex}'), '{day}', {slot}, 'AVAILABLE', NULL, NULL);
""";
                await DockerHelpers.MySqlQuery(insertSql, "nodejs-mysql").ConfigureAwait(false);
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Prepared slots for days: {string.Join(", ", days)}");
        Console.ResetColor();
        return days;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"WARNING: could not prepare slots: {ex.Message}");
        Console.ResetColor();
        return new List<string>();
    }
}

async Task RunBasicDayRequest()
{
    var employee = NewEmployeeHex();
    var response = await ApiPost(
        $"{BaseUrl}/requests/day",
        new
        {
            periodIdHex = PeriodHex,
            deptIdHex = DeptHex,
            employeeIdHex = employee,
            day = WeekStart
        }).ConfigureAwait(false);

    runner.AddResult(
        $"day request success ({WeekStart})",
        response.StatusCode == 200 && Status(response) == "SUCCESS",
        $"HTTP {response.StatusCode}");
}

async Task RunIdempotencyTest()
{
    var employee = NewEmployeeHex();
    var headers = new Dictionary<string, string> { { "Idempotency-Key", "demo-idem-extended" } };

    var responseA = await ApiPost(
        $"{BaseUrl}/requests/day",
        new
        {
            periodIdHex = PeriodHex,
            deptIdHex = DeptHex,
            employeeIdHex = employee,
            day = WeekStart
        },
        headers).ConfigureAwait(false);

    var responseB = await ApiPost(
        $"{BaseUrl}/requests/day",
        new
        {
            periodIdHex = PeriodHex,
            deptIdHex = DeptHex,
            employeeIdHex = employee,
            day = WeekStart
        },
        headers).ConfigureAwait(false);

    var idemPassed =
        responseA.StatusCode == 200 &&
        responseB.StatusCode == 200 &&
        Status(responseA) == Status(responseB) &&
        SlotId(responseA) == SlotId(responseB);

    runner.AddResult(
        "idempotency returns same result",
        idemPassed,
        $"HTTP {responseA.StatusCode}/{responseB.StatusCode}");
}

async Task RunConcurrencyChecks(List<string> days)
{
    if (days.Count == 0)
    {
        runner.AddResult("concurrency checks skipped", false, "slot preparation failed");
        return;
    }

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"\nRunning concurrency tests ({ConcurrencyAttemptsPerDay} attempts per day)...");
    Console.ResetColor();

    foreach (var day in days)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\nDay {day}");
        Console.ResetColor();

        var tasks = Enumerable.Range(0, ConcurrencyAttemptsPerDay)
            .Select(async _ =>
            {
                await Task.Delay(Random.Shared.Next(0, 150)).ConfigureAwait(false);

                try
                {
                    var response = await ApiPost(
                        $"{BaseUrl}/requests/day",
                        new
                        {
                            periodIdHex = PeriodHex,
                            deptIdHex = DeptHex,
                            employeeIdHex = NewEmployeeHex(),
                            day
                        }).ConfigureAwait(false);
                    return response.StatusCode;
                }
                catch
                {
                    return 0;
                }
            })
            .ToList();

        var statusCodes = await Task.WhenAll(tasks).ConfigureAwait(false);
        var okCount = statusCodes.Count(code => code == 200);
        var conflicts = statusCodes.Count(code => code == 409);
        var others = statusCodes.Count(code => code != 200 && code != 409);

        Console.WriteLine($"200: {okCount} | 409: {conflicts} | other: {others}");

        var capacityRespected = okCount <= 3;
        var conflictExpected = ConcurrencyAttemptsPerDay <= 3 || conflicts >= 1;
        var onlyExpectedCodes = others == 0;
        var passed = capacityRespected && conflictExpected && onlyExpectedCodes;

        runner.AddResult(
            $"concurrency cap {day} (<=3 succeed)",
            passed,
            $"OK={okCount}, 409={conflicts}, other={others}");
    }
}

async Task RunDatabaseChecks(List<string> days)
{
    if (days.Count == 0)
    {
        runner.AddResult("DB checks skipped", false, "slot preparation failed");
        return;
    }

    var firstDay = days.First();
    var lastDay = days.Last();

    var allocationQuery = $"""
SELECT day, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{firstDay}' AND '{lastDay}'
GROUP BY day
HAVING COUNT(*) > 3;
""";
    var allocationResult = await DockerHelpers.MySqlQuery(allocationQuery, "nodejs-mysql").ConfigureAwait(false);
    var allocationOk = string.IsNullOrWhiteSpace(allocationResult) || allocationResult.Trim().Length < 10;
    runner.AddResult(
        $"DB [{firstDay}..{lastDay}]: no more than 3 ALLOCATED per day",
        allocationOk,
        string.Empty);

    var duplicateQuery = $"""
SELECT day, slot_no, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{firstDay}' AND '{lastDay}'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
""";
    var duplicateResult = await DockerHelpers.MySqlQuery(duplicateQuery, "nodejs-mysql").ConfigureAwait(false);
    var duplicateOk = string.IsNullOrWhiteSpace(duplicateResult) || duplicateResult.Trim().Length < 10;
    runner.AddResult(
        $"DB [{firstDay}..{lastDay}]: no duplicate (day,slot_no)",
        duplicateOk,
        string.Empty);
}
