#!/usr/bin/env dotnet-script
// reset-test-data.csx
// Reset all test data to clean state
// Migrated from PowerShell to C# script

#load "Shared/DockerHelpers.csx"

using System;
using System.Threading.Tasks;

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Reseteando datos de testing...");
Console.ResetColor();

// Reset complete database - Note: piloto-Net uses PostgreSQL with TEXT columns (not bytea)
try
{
    // Update day_slots - IDs are stored as hex strings in TEXT columns
    var updateQuery = @"
    UPDATE day_slots
    SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
    WHERE period_id = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'
      AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb';
    ";
    await DockerHelpers.PostgreSqlQuery(updateQuery, "dotnet-postgres");

    // Delete idempotency keys and audit events
    await DockerHelpers.PostgreSqlQuery("DELETE FROM idempotency_keys;", "dotnet-postgres");
    await DockerHelpers.PostgreSqlQuery("DELETE FROM audit_events;", "dotnet-postgres");

    // Get count of available slots
    var countQuery = @"
    SELECT 'Reset completo:' as message,
           COUNT(*) as available_slots
    FROM day_slots
    WHERE status = 'AVAILABLE'
      AND period_id = 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa';
    ";
    var result = await DockerHelpers.PostgreSqlQuery(countQuery, "dotnet-postgres");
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
