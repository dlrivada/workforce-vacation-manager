#!/usr/bin/env dotnet-script
// test-api-dotnet.csx - Adaptado para API .NET con SQLite
// Migrado de PowerShell a C# para aprovechar .NET 10 + C# 13

#load "Shared/TestHelpers.csx"

// --- Config para .NET API ---
var BASE = "http://localhost:8080";  // Puerto de la API .NET
var PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
var DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
var DAY1 = "2025-11-01";   // test básico
var DAY2 = "2025-11-02";   // test idempotencia
var DAY3 = "2025-11-10";   // test overbooking
var WEEK = new[] { "2025-11-03", "2025-11-04", "2025-11-05", "2025-11-06", "2025-11-07" };  // semana completa

// --- Helpers ---
var runner = new TestRunner();

// --- Iniciar tests ---
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Iniciando tests para API .NET con SQLite...");
Console.ResetColor();

// Limpiar datos existentes
try
{
    var cleanupResponse = await ApiGet($"{BASE}/requests/cleanup", new Dictionary<string, string>());
    if (cleanupResponse.StatusCode == 200 || cleanupResponse.StatusCode == 204)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Datos limpiados para testing");
        Console.ResetColor();
    }
}
catch
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("⚠️ No se pudo limpiar datos automáticamente");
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

// week request - Node.js usa 'startDay' no 'days'
var EMP7 = NewEmployeeHex();
var r4 = await ApiPost($"{BASE}/requests/week", new
{
    periodIdHex = PERIOD,
    deptIdHex = DEPT,
    employeeIdHex = EMP7,
    startDay = WEEK[0]
});
runner.AddResult(
    "week request success",
    r4.StatusCode == 200 && r4.Body?.status == "SUCCESS",
    $"HTTP {r4.StatusCode}, Status: {r4.Body?.status}"
);

// Validaciones (fechas inválidas)
var EMP8 = NewEmployeeHex();
var r5a = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP8, day = "1900-01-01" });
var r5b = await ApiPost($"{BASE}/requests/day", new { periodIdHex = PERIOD, deptIdHex = DEPT, employeeIdHex = EMP8, day = "01-10-2025" });
runner.AddResult(
    "input validation (invalid dates)",
    r5a.StatusCode == 400 && r5b.StatusCode == 400,
    $"HTTPs {r5a.StatusCode}/{r5b.StatusCode}"
);

// Validación de IDs inválidos
var r6 = await ApiPost($"{BASE}/requests/day", new { periodIdHex = "INVALID", deptIdHex = DEPT, employeeIdHex = EMP8, day = DAY1 });
runner.AddResult(
    "input validation (invalid IDs)",
    r6.StatusCode == 400 && r6.Body?.status == "INVALID_ID",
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
