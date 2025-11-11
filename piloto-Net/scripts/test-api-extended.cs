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
const string PeriodHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string DeptHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string WeekStart = "2025-10-06";
const int NumDays = 7;
const int ConcurrencyAttemptsPerDay = 10;

var runner = new TestRunner();

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Inicializando datos para test extendido...");
Console.ResetColor();

static string? Status(ApiResponse response) => response.GetString("status");
static string? Day(ApiResponse response) => response.GetString("day");

var targetDays = await PrepareSlots().ConfigureAwait(false);
runner.AddResult("health endpoint", await TestApiHealth(BaseUrl).ConfigureAwait(false), string.Empty);

await RunSmokeTests().ConfigureAwait(false);
await RunDailyConcurrency(targetDays).ConfigureAwait(false);
await RunDatabaseChecks(targetDays).ConfigureAwait(false);

runner.PrintSummary();

if (runner.PassedCount == runner.TotalCount)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ OK: límite de 3 reservas por día y manejo correcto de conflictos.");
}
else
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ Fallos detectados: revisa detalles y logs de la API.");
}
Console.ResetColor();
Environment.Exit(runner.GetExitCode());

async Task<List<string>> PrepareSlots()
{
    try
    {
        var startDate = DateTime.ParseExact(WeekStart, "yyyy-MM-dd", null);
        var days = Enumerable.Range(0, NumDays)
            .Select(i => startDate.AddDays(i).ToString("yyyy-MM-dd"))
            .ToList();

        var deleteSql = $"""
            DELETE FROM day_slots
            WHERE period_id = '{PeriodHex}'
              AND dept_id = '{DeptHex}'
              AND day BETWEEN '{days.First()}' AND '{days.Last()}';
        """;
        await DockerHelpers.PostgreSqlQuery(deleteSql, "dotnet-postgres").ConfigureAwait(false);

        foreach (var day in days)
        {
            for (var slot = 0; slot < 3; slot++)
            {
                var insertSql = $"""
                    INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
                    VALUES ('{PeriodHex}', '{DeptHex}', '{day}', {slot}, 'AVAILABLE');
                """;
                await DockerHelpers.PostgreSqlQuery(insertSql, "dotnet-postgres").ConfigureAwait(false);
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✅ Slots específicos creados (3 por día) para fechas del test: {string.Join(", ", days)}");
        Console.ResetColor();
        return days;
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Error preparando datos: {ex.Message}");
        Console.ResetColor();
        return new List<string>();
    }
}

async Task RunSmokeTests()
{
    var employee = NewEmployeeHex();
    const string smokeDay = "2025-10-01";

    var createSmokeSlotSql = $"""
        INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
        VALUES ('{PeriodHex}', '{DeptHex}', '{smokeDay}', 0, 'AVAILABLE')
        ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING;
    """;
    await DockerHelpers.PostgreSqlQuery(createSmokeSlotSql, "dotnet-postgres").ConfigureAwait(false);

    var smokeResponse = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = PeriodHex,
        deptIdHex = DeptHex,
        employeeIdHex = employee,
        day = smokeDay
    }).ConfigureAwait(false);

    runner.AddResult(
        $"day request success ({smokeDay} EMP1)",
        smokeResponse.StatusCode == 200 && Status(smokeResponse) == "SUCCESS",
        $"HTTP {smokeResponse.StatusCode}");

    const string idemDay = "2025-10-02";
    var createIdemSlotSql = $"""
        INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
        VALUES ('{PeriodHex}', '{DeptHex}', '{idemDay}', 0, 'AVAILABLE')
        ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING;
    """;
    await DockerHelpers.PostgreSqlQuery(createIdemSlotSql, "dotnet-postgres").ConfigureAwait(false);

    const string headerKey = "demo-idem-02";
    var headers = new Dictionary<string, string> { { "Idempotency-Key", headerKey } };

    var responseA = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = PeriodHex,
        deptIdHex = DeptHex,
        employeeIdHex = employee,
        day = idemDay
    }, headers).ConfigureAwait(false);

    var responseB = await ApiPost($"{BaseUrl}/requests/day", new
    {
        periodIdHex = PeriodHex,
        deptIdHex = DeptHex,
        employeeIdHex = employee,
        day = idemDay
    }, headers).ConfigureAwait(false);

    var idemOk = responseA.StatusCode == 200 &&
                 responseB.StatusCode == 200 &&
                 Status(responseA) == Status(responseB) &&
                 Day(responseA) == Day(responseB);

    runner.AddResult(
        "idempotency same key returns same result",
        idemOk,
        $"HTTPs {responseA.StatusCode}/{responseB.StatusCode}");
}

async Task RunDailyConcurrency(List<string> days)
{
    if (days.Count == 0)
    {
        runner.AddResult("concurrency checks skipped", false, "No days prepared");
        return;
    }

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"\n=== Concurrency per day ({ConcurrencyAttemptsPerDay} attempts) ===");
    Console.ResetColor();

    foreach (var day in days)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n--- Día {day} ---");
        Console.ResetColor();

        var tasks = Enumerable.Range(0, ConcurrencyAttemptsPerDay)
            .Select(async _ =>
            {
                var payload = new
                {
                    periodIdHex = PeriodHex,
                    deptIdHex = DeptHex,
                    employeeIdHex = NewEmployeeHex(),
                    day
                };

                await Task.Delay(Random.Shared.Next(0, 150)).ConfigureAwait(false);

                try
                {
                    var response = await ApiPost($"{BaseUrl}/requests/day", payload).ConfigureAwait(false);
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

        Console.WriteLine($"200: {okCount} | 409: {conflicts} | otros: {others}");

        var capOk = okCount <= 3;
        var hasConflict = ConcurrencyAttemptsPerDay > 3 ? conflicts >= 1 : true;
        var onlyExpectedCodes = others == 0;

        var dayPass = capOk && hasConflict && onlyExpectedCodes;
        runner.AddResult(
            $"concurrency cap {day} (<=3 succeed, 409 thereafter)",
            dayPass,
            $"OK={okCount}, 409={conflicts}, other={others}");
    }
}

async Task RunDatabaseChecks(List<string> days)
{
    if (days.Count == 0)
    {
        runner.AddResult("DB checks skipped", false, "No days prepared");
        return;
    }

    var from = days.First();
    var to = days.Last();

    var query1 = $"""
        SELECT day, COUNT(*) cnt
        FROM day_slots
        WHERE status='ALLOCATED' AND day BETWEEN '{from}' AND '{to}'
        GROUP BY day
        HAVING COUNT(*) > 3;
    """;

    var result1 = await DockerHelpers.PostgreSqlQuery(query1, "dotnet-postgres").ConfigureAwait(false);
    runner.AddResult(
        $"DB [{from}..{to}]: no more than 3 ALLOCATED/day",
        string.IsNullOrWhiteSpace(result1),
        string.Empty);

    var query2 = $"""
        SELECT day, slot_no, COUNT(*) cnt
        FROM day_slots
        WHERE status='ALLOCATED' AND day BETWEEN '{from}' AND '{to}'
        GROUP BY day, slot_no
        HAVING COUNT(*) > 1;
    """;

    var result2 = await DockerHelpers.PostgreSqlQuery(query2, "dotnet-postgres").ConfigureAwait(false);
    runner.AddResult(
        $"DB [{from}..{to}]: no duplicate (day,slot_no) in ALLOCATED",
        string.IsNullOrWhiteSpace(result2),
        string.Empty);
}
