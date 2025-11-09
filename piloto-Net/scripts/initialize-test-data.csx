#!/usr/bin/env dotnet-script
// initialize-test-data.csx
// Initialize test data in database for .NET API benchmarks
// Migrated from PowerShell to C# script - Corrected for PostgreSQL

#load "Shared/DockerHelpers.csx"

using System;
using System.Threading.Tasks;

// Generate UUIDs for period_id and dept_id
var periodId = "11111111-1111-1111-1111-111111111111";
var deptId = "22222222-2222-2222-2222-222222222222";

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Inicializando datos de prueba para API .NET...");
Console.ResetColor();

// Define SQL query to create test slots - Adapted for PostgreSQL
var sql = $@"
INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
SELECT
    decode(REPLACE('{periodId}', '-', ''), 'hex'),
    decode(REPLACE('{deptId}', '-', ''), 'hex'),
    ('2023-01-01'::date + d.num * INTERVAL '1 day')::date,
    s.slot_no,
    'AVAILABLE'
FROM
    (SELECT generate_series(0, 9) AS num) d
CROSS JOIN
    (SELECT generate_series(1, 10) AS slot_no) s
WHERE NOT EXISTS (
    SELECT 1
    FROM day_slots ds
    WHERE ds.day = ('2023-01-01'::date + d.num * INTERVAL '1 day')::date
    AND ds.slot_no = s.slot_no
    AND ds.period_id = decode(REPLACE('{periodId}', '-', ''), 'hex')
)
LIMIT 100;
";

try
{
    // Execute SQL query in PostgreSQL container
    var result = await DockerHelpers.PostgreSqlQuery(sql, "piloto-net-postgres-1");
    Console.WriteLine(result);

    // Verify created slots
    var verifyQuery = "SELECT COUNT(*) AS slots_count FROM day_slots WHERE status = 'AVAILABLE';";
    var countResult = await DockerHelpers.PostgreSqlQuery(verifyQuery, "piloto-net-postgres-1");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos de prueba inicializados correctamente para la API .NET");
    Console.WriteLine($"Slots disponibles: {countResult.Trim()}");
    Console.ResetColor();

    Environment.Exit(0);
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error inicializando datos: {ex.Message}");
    Console.ResetColor();

    Environment.Exit(1);
}
