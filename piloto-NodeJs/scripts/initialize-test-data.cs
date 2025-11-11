#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotNodeScripts.Shared;

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Inicializando datos de testing...");
Console.ResetColor();

try
{
    await SeedSlots().ConfigureAwait(false);
    await ShowSlotCount().ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos inicializados - listos para testing");
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error al inicializar datos: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}
finally
{
    Console.ResetColor();
}

static async Task SeedSlots()
{
    const string insertSql = """
DELETE FROM day_slots
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;

INSERT INTO day_slots (id, period_id, dept_id, day, slot_no, status, employee_id, held_until)
SELECT
    UUID(),
    UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA'),
    UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB'),
    CONCAT('2025-10-', LPAD(d.day_num, 2, '0')),
    s.slot_num,
    'AVAILABLE',
    NULL,
    NULL
FROM
    (SELECT 15 AS day_num UNION SELECT 16 UNION SELECT 17 UNION SELECT 18 UNION SELECT 19
     UNION SELECT 20 UNION SELECT 21 UNION SELECT 22 UNION SELECT 23 UNION SELECT 24) d,
    (SELECT 1 AS slot_num UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 UNION SELECT 5
     UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9 UNION SELECT 10) s;
""";

    await DockerHelpers.MySqlQuery(insertSql).ConfigureAwait(false);
}

static async Task ShowSlotCount()
{
    const string countSql = """
SELECT COUNT(*) AS total_slots
FROM day_slots
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');
""";

    var result = await DockerHelpers.MySqlQuery(countSql).ConfigureAwait(false);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nTotal de slots creados:");
    Console.ResetColor();
    Console.WriteLine(result);
}
