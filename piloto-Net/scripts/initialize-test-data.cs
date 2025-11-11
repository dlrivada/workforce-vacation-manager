#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;

var periodId = "11111111111111111111111111111111";
var deptId = "22222222222222222222222222222222";

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Inicializando datos de prueba para API .NET...");
Console.ResetColor();

var sql = $"""
INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
SELECT
    '{periodId}',
    '{deptId}',
    TO_CHAR(('2023-01-01'::date + d.num * INTERVAL '1 day'), 'YYYY-MM-DD'),
    s.slot_no,
    'AVAILABLE'
FROM
    (SELECT generate_series(0, 9) AS num) d
CROSS JOIN
    (SELECT generate_series(1, 10) AS slot_no) s
WHERE NOT EXISTS (
    SELECT 1
    FROM day_slots ds
    WHERE ds.day = TO_CHAR(('2023-01-01'::date + d.num * INTERVAL '1 day'), 'YYYY-MM-DD')
    AND ds.slot_no = s.slot_no
    AND ds.period_id = '{periodId}'
)
LIMIT 100;
""";

try
{
    var result = await DockerHelpers.PostgreSqlQuery(sql, "dotnet-postgres").ConfigureAwait(false);
    Console.WriteLine(result);

    var verifyQuery = "SELECT COUNT(*) AS slots_count FROM day_slots WHERE status = 'AVAILABLE';";
    var countResult = await DockerHelpers.PostgreSqlQuery(verifyQuery, "dotnet-postgres").ConfigureAwait(false);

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
