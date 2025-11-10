#!/usr/bin/env dotnet-script
// reset-test-data.csx
// Reset all data to clean state for testing
// Migrated from PowerShell to C# for .NET 10 + C# 14

#load "Shared/DockerHelpers.csx"

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Reseteando datos de testing...");
Console.ResetColor();

try
{
    // Reset complete database
    var resetQuery = @"
        UPDATE day_slots
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
    ";

    await DockerHelpers.MySqlQuery(resetQuery, "nodejs-mysql");

    // Get count of available slots
    var countQuery = @"
        SELECT COUNT(*) as available_slots
        FROM day_slots
        WHERE status = 'AVAILABLE'
          AND period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA');
    ";

    var countResult = await DockerHelpers.MySqlQuery(countQuery, "nodejs-mysql");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos reseteados - listos para testing");
    Console.WriteLine($"\nSlots disponibles:");
    Console.WriteLine(countResult);
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error al resetear datos: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}
