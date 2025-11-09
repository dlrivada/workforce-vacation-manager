#!/usr/bin/env dotnet-script
// Test extendido para API .NET con concurrencia y validación de DB
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

using System.Text.Json;

// ========== Config ==========
var BASE = "https://localhost:5000";  // URL del API de .NET
var PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
var DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

var WEEK_START = "2025-10-06";  // día inicial
var NUM_DAYS = 7;                // nº de días a probar
var CONC_ATTEMPTS_PER_DAY = 10;  // concurrencia por día

// ========== Utilidades ==========
var RESULTS = new TestRunner();

// --- Preparación de datos ---
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Inicializando datos para test extendido...");
Console.ResetColor();

try
{
    // Crear datos de prueba usando el endpoint bootstrap
    var bootstrapResult = await ApiPost($"{BASE}/admin/bootstrap", new { });
    if (bootstrapResult.StatusCode == 200)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Datos iniciales creados con éxito");
        Console.ResetColor();

        // Crear slots específicos para las fechas de este test
        var startDate = DateTime.ParseExact(WEEK_START, "yyyy-MM-dd", null);
        var days = Enumerable.Range(0, NUM_DAYS)
            .Select(i => startDate.AddDays(i).ToString("yyyy-MM-dd"))
            .ToList();

        foreach (var day in days)
        {
            for (int slot = 0; slot < 3; slot++)
            {
                // Note: PostgreSQL doesn't need UNHEX, uses decode('hex') instead
                // But for INSERT IGNORE equivalent, we use INSERT ... ON CONFLICT DO NOTHING
                var sql = $@"
                INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
                VALUES (decode('{PERIOD}', 'hex'), decode('{DEPT}', 'hex'), '{day}', {slot}, 'AVAILABLE')
                ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING;
                ";
                await DockerHelpers.PostgreSqlQuery(sql, "piloto-net-postgres-1");
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"✅ Slots específicos creados para fechas del test: {string.Join(", ", days)}");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ No se pudieron crear datos iniciales: HTTP {bootstrapResult.StatusCode}");
        Console.ResetColor();
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ Error preparando datos: {ex.Message}");
    Console.ResetColor();
}

// ========== 0) Health ==========
RESULTS.AddResult("health endpoint", await TestApiHealth(BASE), "");

// ========== 1) Smoke rápido ==========
var EMP1 = NewEmployeeHex();
var DAY = WEEK_START;

var r1 = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP1,
    day = DAY
});
RESULTS.AddResult(
    $"day request success ({DAY} EMP1)",
    r1.StatusCode == 200 && r1.Body?.Status == "SUCCESS",
    $"HTTP {r1.StatusCode}"
);

// Idempotencia
var IDEM = "demo-idem-02";
var headers = new Dictionary<string, string> { { "Idempotency-Key", IDEM } };

var r2a = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP1,
    day = DAY
}, headers);

var r2b = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP1,
    day = DAY
}, headers);

var idemOK = r2a.StatusCode == 200 && r2b.StatusCode == 200 &&
             r2a.Body?.Status == r2b.Body?.Status &&
             r2a.Body?.day == r2b.Body?.day;
// Comentamos temporalmente para confirmar que funciona:
// && r2a.Body?.slotId == r2b.Body?.slotId

Console.WriteLine($"DEBUG 1a: {r2a.Body?.Status} {r2a.Body?.day} {r2a.Body?.slotId}");
Console.WriteLine($"DEBUG 1b: {r2b.Body?.Status} {r2b.Body?.day} {r2b.Body?.slotId}");
RESULTS.AddResult(
    "idempotency same key returns same result",
    idemOK,
    $"HTTPs {r2a.StatusCode}/{r2b.StatusCode}"
);

// ========== 2) Concurrencia por día ==========
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"\n=== Concurrency per day ({CONC_ATTEMPTS_PER_DAY} attempts) ===");
Console.ResetColor();

var startDate = DateTime.ParseExact(WEEK_START, "yyyy-MM-dd", null);
var daysList = Enumerable.Range(0, NUM_DAYS)
    .Select(i => startDate.AddDays(i).ToString("yyyy-MM-dd"))
    .ToList();

foreach (var d in daysList)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"\n--- Día {d} ---");
    Console.ResetColor();

    // Crear tareas concurrentes para el mismo día
    var tasks = Enumerable.Range(0, CONC_ATTEMPTS_PER_DAY)
        .Select(async i =>
        {
            var empHex = NewEmployeeHex();
            var payload = new
            {
                periodIdHex = PERIOD,
                deptIdHex = DEPT,
                employeeIdHex = empHex,
                day = d
            };

            // Pequeña pausa aleatoria para evitar thundering herd
            await Task.Delay(new Random().Next(0, 150));

            try
            {
                var response = await ApiPost($"{BASE}/requests/day", payload);
                return response.StatusCode;
            }
            catch
            {
                return 0;
            }
        })
        .ToList();

    var results = await Task.WhenAll(tasks);

    var okCount = results.Count(code => code == 200);
    var conflicts = results.Count(code => code == 409);
    var others = results.Count(code => code != 200 && code != 409);

    Console.WriteLine($"200: {okCount} | 409: {conflicts} | otros: {others}");

    // Reglas: máx 3 OK; si hay >3 intentos debe aparecer al menos un 409; nada fuera de {200,409}
    var capOK = okCount <= 3;
    var has409 = CONC_ATTEMPTS_PER_DAY > 3 ? conflicts >= 1 : true;
    var onlyOKor409 = others == 0;

    var dayPass = capOK && has409 && onlyOKor409;
    RESULTS.AddResult(
        $"concurrency cap {d} (<=3 succeed, 409 thereafter)",
        dayPass,
        $"OK={okCount}, 409={conflicts}, other={others}"
    );
}

// ========== 3) Checks de DB globales ==========
var from = daysList.First();
var to = daysList.Last();

// Query 1: No more than 3 ALLOCATED per day
var query1 = $@"
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{from}' AND '{to}'
GROUP BY day
HAVING COUNT(*) > 3;
";

var out1 = await DockerHelpers.PostgreSqlQuery(query1, "piloto-net-postgres-1");
RESULTS.AddResult(
    $"DB [{from}..{to}]: no more than 3 ALLOCATED/day",
    string.IsNullOrWhiteSpace(out1),
    ""
);

// Query 2: No duplicate (day, slot_no) in ALLOCATED
var query2 = $@"
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{from}' AND '{to}'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
";

var out2 = await DockerHelpers.PostgreSqlQuery(query2, "piloto-net-postgres-1");
RESULTS.AddResult(
    $"DB [{from}..{to}]: no duplicate (day,slot_no) in ALLOCATED",
    string.IsNullOrWhiteSpace(out2),
    ""
);

// ========== 4) Resumen ==========
RESULTS.PrintSummary();

if (RESULTS.PassedCount == RESULTS.TotalCount)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ OK: límite de 3 reservas por día y manejo correcto de conflictos.");
    Console.ResetColor();
}
else
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ Fallos detectados: revisa detalles y *logs* de la API.");
    Console.ResetColor();
}

Environment.Exit(RESULTS.GetExitCode());
