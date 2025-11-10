#!/usr/bin/env dotnet-script
// initialize-test-data.csx
// Initialize test data in database
// Migrated from PowerShell to C# for .NET 10 + C# 14

#load "Shared/DockerHelpers.csx"

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("🔄 Inicializando datos de testing...");
Console.ResetColor();

try
{
    // Initialize test data in database
    var initQuery = @"
        -- First delete any existing data to avoid duplicates
        DELETE FROM day_slots
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;

        -- Insert slots for each test day (10 slots per day)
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
    ";

    await DockerHelpers.MySqlQuery(initQuery, "nodejs-mysql");

    // Verify slots were created
    var countQuery = @"
        SELECT COUNT(*) as total_slots
        FROM day_slots
        WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
          AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');
    ";

    var countResult = await DockerHelpers.MySqlQuery(countQuery, "nodejs-mysql");

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos inicializados - listos para testing");
    Console.WriteLine($"\nTotal de slots creados:");
    Console.WriteLine(countResult);
    Console.ResetColor();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error al inicializar datos: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}
