#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotNodeScripts.Shared;

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Reseteando datos de testing...");
Console.ResetColor();

try
{
    await ResetSlots().ConfigureAwait(false);
    await ShowAvailableSlots().ConfigureAwait(false);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos reseteados - listos para testing");
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error al resetear datos: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}
finally
{
    Console.ResetColor();
}

static async Task ResetSlots()
{
    const string resetSql = """
UPDATE day_slots
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;
""";

    await DockerHelpers.MySqlQuery(resetSql).ConfigureAwait(false);
}

static async Task ShowAvailableSlots()
{
    const string countSql = """
SELECT COUNT(*) AS available_slots
FROM day_slots
WHERE status = 'AVAILABLE'
  AND period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA');
""";

    var result = await DockerHelpers.MySqlQuery(countSql).ConfigureAwait(false);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("\nSlots disponibles:");
    Console.ResetColor();
    Console.WriteLine(result);
}
