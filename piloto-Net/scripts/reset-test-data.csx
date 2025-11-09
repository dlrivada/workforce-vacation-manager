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

// Reset complete database - Note: piloto-Net uses PostgreSQL, not MySQL
var resetQuery = @"
UPDATE day_slots
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
WHERE period_id = decode('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA', 'hex')
  AND dept_id = decode('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB', 'hex');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;

SELECT 'Reset completo:' as message,
       COUNT(*) as available_slots
FROM day_slots
WHERE status = 'AVAILABLE'
  AND period_id = decode('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA', 'hex');
";

try
{
    var result = await DockerHelpers.PostgreSqlQuery(resetQuery, "piloto-net-postgres-1");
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
