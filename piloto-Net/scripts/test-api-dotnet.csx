#!/usr/bin/env dotnet-script
// test-api-dotnet.csx - Tests completos para API .NET con PostgreSQL
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

// --- Config para .NET API ---
var BASE = "https://localhost:5000";  // Puerto de la API .NET (HTTPS)
var PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
var DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
var DAY1 = "2025-11-01";   // test básico
var DAY2 = "2025-11-02";   // test idempotencia
var DAY3 = "2025-11-10";   // test overbooking
var WEEK_START = "2025-11-03";  // semana completa (7 días desde aquí)

// --- Helpers ---
var runner = new TestRunner();

// --- Iniciar tests ---
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Iniciando tests para API .NET con PostgreSQL...");
Console.ResetColor();

// Limpiar datos existentes en PostgreSQL
try
{
    var deleteSql = $@"
        DELETE FROM day_slots
        WHERE period_id = '{PERIOD}'
          AND dept_id = '{DEPT}'
          AND day BETWEEN '2025-11-01' AND '2025-11-10';
    ";
    await DockerHelpers.PostgreSqlQuery(deleteSql, "dotnet-postgres");

    // Crear slots para testing (3 por día)
    var testDays = new[] { DAY1, DAY2, DAY3, "2025-11-03", "2025-11-04", "2025-11-05", "2025-11-06", "2025-11-07", "2025-11-08", "2025-11-09" };
    foreach (var day in testDays)
    {
        for (int slot = 0; slot < 3; slot++)
        {
            var insertSql = $@"
                INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
                VALUES ('{PERIOD}', '{DEPT}', '{day}', {slot}, 'AVAILABLE')
                ON CONFLICT (period_id, dept_id, day, slot_no) DO NOTHING;
            ";
            await DockerHelpers.PostgreSqlQuery(insertSql, "dotnet-postgres");
        }
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos limpiados y slots creados para testing");
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ Error preparando datos: {ex.Message}");
    Console.ResetColor();
}

// Health check
runner.AddResult("health endpoint", await TestApiHealth(BASE), "");

// --- 1) /requests/day ---
var EMP = NewEmployeeHex();
var r1 = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP,
    day = DAY1
});
runner.AddResult(
    $"day request success ({DAY1})",
    r1.StatusCode == 200 && r1.Body?.status == "SUCCESS",
    $"HTTP {r1.StatusCode}, Status: {r1.Body?.status}"
);

// idempotencia (usando la misma clave de empleado + día)
var EMP2 = NewEmployeeHex();
var r2a = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP2,
    day = DAY2
});
var r2b = await ApiPost($"{BASE}/requests/day", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP2,
    day = DAY2
});
var idemOK = r2a.StatusCode == 200 && r2b.StatusCode == 200 && r2a.Body?.status == r2b.Body?.status;
runner.AddResult(
    "idempotency same employee+day returns same result",
    idemOK,
    $"HTTPs {r2a.StatusCode}/{r2b.StatusCode}, Status: {r2a.Body?.status}/{r2b.Body?.status}"
);

// overbooking (más de 3 empleados para mismo día - configurado con MaxEmployees=3)
var EMP3 = NewEmployeeHex();
var EMP4 = NewEmployeeHex();
var EMP5 = NewEmployeeHex();
var EMP6 = NewEmployeeHex();

var r3a = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP3, day = DAY3 });
var r3b = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP4, day = DAY3 });
var r3c = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP5, day = DAY3 });
var r3d = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP6, day = DAY3 });

var overbookOK = r3a.StatusCode == 200 && r3a.Body?.status == "SUCCESS" &&
                 r3b.StatusCode == 200 && r3b.Body?.status == "SUCCESS" &&
                 r3c.StatusCode == 200 && r3c.Body?.status == "SUCCESS" &&
                 r3d.StatusCode == 409 && r3d.Body?.status == "FULL";
runner.AddResult(
    "overbooking protection (max 3 per day)",
    overbookOK,
    $"HTTPs: {r3a.StatusCode}/{r3b.StatusCode}/{r3c.StatusCode}/{r3d.StatusCode}, Status: {r3a.Body?.status}/{r3b.Body?.status}/{r3c.Body?.status}/{r3d.Body?.status}"
);

// week request (7 días consecutivos desde startDay)
var EMP7 = NewEmployeeHex();
var r4 = await ApiPost($"{BASE}/requests/week", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP7,
    startDay = WEEK_START
});
runner.AddResult(
    "week request success",
    r4.StatusCode == 200 && r4.Body?.status == "SUCCESS",
    $"HTTP {r4.StatusCode}, Status: {r4.Body?.status}"
);

// Validaciones (fecha histórica - antes de 2025)
var EMP8 = NewEmployeeHex();
var r5 = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP8, day = "1900-01-01" });
runner.AddResult(
    "input validation (date too old)",
    r5.StatusCode == 400,
    $"HTTP {r5.StatusCode}"
);

// Validación de formato de fecha inválido
var EMP9 = NewEmployeeHex();
var r5b = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP9, day = "not-a-date" });
runner.AddResult(
    "input validation (invalid date format)",
    r5b.StatusCode == 400,
    $"HTTP {r5b.StatusCode}"
);

// Validación de IDs inválidos (menos de 32 caracteres)
var r6 = await ApiPost($"{BASE}/requests/day", new { periodIdHex = "INVALID", deptIdHex = DEPT, employeeIdHex = EMP8, day = DAY1 });
runner.AddResult(
    "input validation (invalid period ID)",
    r6.StatusCode == 400,
    $"HTTP {r6.StatusCode}, Status: {r6.Body?.status}"
);

// --- Resumen ---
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
