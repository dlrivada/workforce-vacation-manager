#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Reseteando datos de testing...");
Console.ResetColor();

try
{
    var updateQuery = """
    UPDATE day_slots
    SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
    WHERE period_id = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
      AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb';
    """;
    await DockerHelpers.PostgreSqlQuery(updateQuery, "dotnet-postgres").ConfigureAwait(false);

    await DockerHelpers.PostgreSqlQuery("DELETE FROM idempotency_keys;", "dotnet-postgres").ConfigureAwait(false);
    await DockerHelpers.PostgreSqlQuery("DELETE FROM audit_events;", "dotnet-postgres").ConfigureAwait(false);

    var countQuery = """
    SELECT 'Reset completo:' AS message,
           COUNT(*) AS available_slots
    FROM day_slots
    WHERE status = 'AVAILABLE'
      AND period_id = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa';
    """;
    var result = await DockerHelpers.PostgreSqlQuery(countQuery, "dotnet-postgres").ConfigureAwait(false);
    Console.WriteLine(result);

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos reseteados - listos para testing");
    Console.ResetColor();

    Environment.Exit(0);
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error reseteando datos: {ex.Message}");
    Console.ResetColor();

    Environment.Exit(1);
}
