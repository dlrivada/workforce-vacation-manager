#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Collections.Generic;
using System.Linq;
using static PilotScripts.Shared.ScriptGlobals;

const string BaseUrl = "https://localhost:5000";
const string Period = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string Dept = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string Day1 = "2025-11-01";
const string Day2 = "2025-11-02";
const string Day3 = "2025-11-10";
const string WeekStart = "2025-11-03";

var runner = new TestRunner();

static string? Status(ApiResponse response) => response.GetString("status");

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Iniciando tests para API .NET con PostgreSQL...");
Console.ResetColor();

await PrepareData().ConfigureAwait(false);

runner.AddResult("health endpoint", await TestApiHealth(BaseUrl).ConfigureAwait(false), string.Empty);

await RunDayRequestTests().ConfigureAwait(false);
await RunIdempotencyTests().ConfigureAwait(false);
await RunOverbookingTests().ConfigureAwait(false);
await RunWeekRequestTests().ConfigureAwait(false);
await RunValidationTests().ConfigureAwait(false);

Console.WriteLine();
runner.PrintSummary();

if (runner.PassedCount != runner.TotalCount)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ Hay fallos. Revisa los detalles arriba.");
    Console.ResetColor();
    Environment.Exit(1);
}
else
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Todos los tests pasaron!");
    Console.ResetColor();
    Environment.Exit(0);
}

async Task PrepareData()
{
    try
    {
        var deleteSql = $"""
            DELETE FROM day_slots
            WHERE period_id = '{Period}'
              AND dept_id = '{Dept}'
              AND day BETWEEN '2025-11-01' AND '2025-11-10';
        """;
        await DockerHelpers.PostgreSqlQuery(deleteSql, "dotnet-postgres").ConfigureAwait(false);

        var testDays = new[] { Day1, Day2, Day3, "2025-11-03", "2025-11-04", "2025-11-05", "2025-11-06", "2025-11-07", "2025-11-08", "2025-11-09" };
        foreach (var day in testDays)
        {
            for (var slot = 0; slot < 3; slot++)
            {
                var insertSql = $"""
                    INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
                    VALUES ('{Period}', '{Dept}', '{day}', {slot}, 'AVAILABLE')
                    ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING;
                """;
                await DockerHelpers.PostgreSqlQuery(insertSql, "dotnet-postgres").ConfigureAwait(false);
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Datos limpiados y slots creados para testing");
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

async Task RunDayRequestTests()
{
    var response = await ApiPost(
        $"{BaseUrl}/requests/day",
        new
        {
            periodIdHex = Period,
            deptIdHex = Dept,
            employeeIdHex = NewEmployeeHex(),
            day = Day1
        }).ConfigureAwait(false);

    runner.AddResult(
        $"day request success ({Day1})",
        response.StatusCode == 200 && Status(response) == "SUCCESS",
        $"HTTP {response.StatusCode}, Status: {Status(response) ?? "<none>"}");
}

async Task RunIdempotencyTests()
{
    var employeeId = NewEmployeeHex();
    var payload = new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = employeeId,
        day = Day2
    };

    var response1 = await ApiPost($"{BaseUrl}/requests/day", payload).ConfigureAwait(false);
    var response2 = await ApiPost($"{BaseUrl}/requests/day", payload).ConfigureAwait(false);

    var idemOk = response1.StatusCode == 200 &&
                 response2.StatusCode == 200 &&
                 Status(response1) == Status(response2);

    runner.AddResult(
        "idempotency same employee+day returns same result",
        idemOk,
        $"HTTPs {response1.StatusCode}/{response2.StatusCode}, Status: {Status(response1) ?? "<none>"}/{Status(response2) ?? "<none>"}");
}

async Task RunOverbookingTests()
{
    var responses = await Task.WhenAll(
        ApiPost($"{BaseUrl}/requests/day", new { periodIdHex = Period, deptIdHex = Dept, employeeIdHex = NewEmployeeHex(), day = Day3 }),
        ApiPost($"{BaseUrl}/requests/day", new { periodIdHex = Period, deptIdHex = Dept, employeeIdHex = NewEmployeeHex(), day = Day3 }),
        ApiPost($"{BaseUrl}/requests/day", new { periodIdHex = Period, deptIdHex = Dept, employeeIdHex = NewEmployeeHex(), day = Day3 }),
        ApiPost($"{BaseUrl}/requests/day", new { periodIdHex = Period, deptIdHex = Dept, employeeIdHex = NewEmployeeHex(), day = Day3 })
    ).ConfigureAwait(false);
    var expectedStatuses = new[] { "SUCCESS", "SUCCESS", "SUCCESS", "FULL" };
    var passed = responses[0].StatusCode == 200 && Status(responses[0]) == expectedStatuses[0]
                 && responses[1].StatusCode == 200 && Status(responses[1]) == expectedStatuses[1]
                 && responses[2].StatusCode == 200 && Status(responses[2]) == expectedStatuses[2]
                 && responses[3].StatusCode == 409 && Status(responses[3]) == expectedStatuses[3];

    runner.AddResult(
        "overbooking protection (max 3 per day)",
        passed,
        $"HTTPs: {string.Join('/', responses.Select(r => r.StatusCode))}, Status: {string.Join('/', responses.Select(r => Status(r) ?? "<none>"))}");
}

async Task RunWeekRequestTests()
{
    var response = await ApiPost($"{BaseUrl}/requests/week", new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = NewEmployeeHex(),
        startDay = WeekStart
    }).ConfigureAwait(false);

    runner.AddResult(
        "week request success",
        response.StatusCode == 200 && Status(response) == "SUCCESS",
        $"HTTP {response.StatusCode}, Status: {Status(response) ?? "<none>"}");
}

async Task RunValidationTests()
{
    var responseOldDate = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = NewEmployeeHex(),
        day = "1900-01-01"
    }).ConfigureAwait(false);

    runner.AddResult(
        "input validation (date too old)",
        responseOldDate.StatusCode == 400,
        $"HTTP {responseOldDate.StatusCode}");

    var responseInvalidFormat = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = Period,
        deptIdHex = Dept,
        employeeIdHex = NewEmployeeHex(),
        day = "not-a-date"
    }).ConfigureAwait(false);

    runner.AddResult(
        "input validation (invalid date format)",
        responseInvalidFormat.StatusCode == 400,
        $"HTTP {responseInvalidFormat.StatusCode}");

    var responseInvalidPeriod = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = "INVALID",
        deptIdHex = Dept,
        employeeIdHex = NewEmployeeHex(),
        day = Day1
    }).ConfigureAwait(false);

    runner.AddResult(
        "input validation (invalid period ID)",
        responseInvalidPeriod.StatusCode == 400,
        $"HTTP {responseInvalidPeriod.StatusCode}, Status: {Status(responseInvalidPeriod) ?? "<none>"}");
}
