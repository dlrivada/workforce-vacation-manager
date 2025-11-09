using Dapper;
using LanguageExt;
using LanguageExt.Common;
using Npgsql;
using System.Data;
using System.Text.Json;
using VacationApi.Domain.Models;
using VacationApi.Domain.Repositories;
using VacationApi.Models;
using VacationApi.Services;
using static LanguageExt.Prelude;

namespace VacationApi.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for vacation allocation data access.
/// All database transactions, locking, and I/O operations happen here.
/// </summary>
public class VacationRepository(string connectionString) : IVacationRepository
{

    // ═══════════════════════════════════════════════════════════════════════
    // QUERY OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<Option<Slot>> FindExistingAllocationAsync(
        string periodId,
        string deptId,
        string employeeId,
        string day)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var slotId = await connection.QueryFirstOrDefaultAsync<long?>(
            @"SELECT id FROM day_slots
              WHERE period_id = @periodId
                AND dept_id = @deptId
                AND employee_id = @employeeId
                AND day = @day
                AND status = 'ALLOCATED'",
            new { periodId, deptId, employeeId, day });

        return slotId.HasValue
            ? Some(new Slot(
                Id: (int)slotId.Value,
                PeriodId: periodId,
                DeptId: deptId,
                Day: DateOnly.Parse(day),
                SlotNo: 0,
                Status: SlotStatus.Allocated,
                EmployeeId: employeeId,
                HeldUntil: null,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: DateTime.UtcNow))
            : None;
    }

    public async Task<bool> HasAvailableSlotsAsync(
        string periodId,
        string deptId,
        string day)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        var count = await connection.QueryFirstOrDefaultAsync<int>(
            @"SELECT COUNT(*) FROM day_slots
              WHERE period_id = @periodId
                AND dept_id = @deptId
                AND day = @day
                AND (status = 'AVAILABLE' OR
                     (status = 'HELD' AND held_until < NOW()))",
            new { periodId, deptId, day });

        return count > 0;
    }

    public async Task<int> CountAvailableDaysAsync(
        string periodId,
        string deptId,
        Seq<string> days)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        return await connection.QueryFirstOrDefaultAsync<int>(
            @"SELECT COUNT(DISTINCT day) FROM day_slots
              WHERE period_id = @periodId
                AND dept_id = @deptId
                AND day = ANY(@days)
                AND (status = 'AVAILABLE' OR
                     (status = 'HELD' AND held_until < NOW()))",
            new { periodId, deptId, days = days.ToArray() });
    }

    // ═══════════════════════════════════════════════════════════════════════
    // COMMAND OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<Either<Error, int>> TryAllocateSlotAsync(
        string periodId,
        string deptId,
        string employeeId,
        string day)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        // EN: Use PostgreSQL advisory lock to serialize allocations for this specific day
        // EN: This creates a mutex per (period, dept, day) combination
        // EN: Lock is automatically released when transaction commits/rolls back
        // ES: Usar bloqueo advisory de PostgreSQL para serializar asignaciones para este día específico
        // ES: Esto crea un mutex por combinación (period, dept, day)
        // ES: El bloqueo se libera automáticamente cuando la transacción confirma/revierte
        var lockKey = $"{periodId}{deptId}{day}".GetHashCode();
        await connection.ExecuteAsync(
            "SELECT pg_advisory_xact_lock(@lockKey)",
            new { lockKey },
            transaction);

        // EN: Step 1: Count current allocations vs total slots (protected by advisory lock)
        // ES: Paso 1: Contar asignaciones actuales vs total de slots (protegido por bloqueo advisory)
        var counts = await connection.QueryFirstAsync<(int allocated, int total)>(
            @"SELECT
                COUNT(*) FILTER (WHERE status = 'ALLOCATED') as allocated,
                COUNT(*) as total
              FROM day_slots
              WHERE period_id = @periodId
                AND dept_id = @deptId
                AND day = @day",
            new { periodId, deptId, day },
            transaction);

        // EN: If limit already reached, don't attempt allocation
        // ES: Si ya se alcanzó el límite, no intentar asignación
        if (counts.allocated >= counts.total)
        {
            await transaction.RollbackAsync();
            return VacationError.NoSlotsAvailable;
        }

        // EN: Step 2: Find and allocate ONE available slot (still protected by advisory lock)
        // ES: Paso 2: Encontrar y asignar UN slot disponible (aún protegido por bloqueo advisory)
        var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
            @"UPDATE day_slots
              SET status = 'ALLOCATED',
                  employee_id = @employeeId,
                  updated_at = NOW()
              WHERE id = (
                  SELECT id FROM day_slots
                  WHERE period_id = @periodId
                    AND dept_id = @deptId
                    AND day = @day
                    AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW()))
                  ORDER BY slot_no
                  LIMIT 1
                  FOR UPDATE SKIP LOCKED
              )
              RETURNING id",
            new { periodId, deptId, employeeId, day },
            transaction);

        await transaction.CommitAsync();

        return slotId.HasValue
            ? Right<Error, int>(slotId.Value)
            : VacationError.NoSlotsAvailable;
    }

    public async Task<Seq<int>> HoldSlotsForWeekAsync(
        string periodId,
        string deptId,
        Seq<string> days,
        DateTime heldUntil)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        var heldIds = new List<int>();

        foreach (var day in days)
        {
            var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
                @"UPDATE day_slots
                  SET status = 'HELD',
                      held_until = @heldUntil,
                      updated_at = NOW()
                  WHERE id = (
                      SELECT id FROM day_slots
                      WHERE period_id = @periodId
                        AND dept_id = @deptId
                        AND day = @day
                        AND (status = 'AVAILABLE' OR
                             (status = 'HELD' AND held_until < NOW()))
                      ORDER BY slot_no
                      LIMIT 1
                      FOR UPDATE SKIP LOCKED
                  )
                  RETURNING id",
                new { periodId, deptId, day, heldUntil },
                transaction);

            if (!slotId.HasValue)
            {
                await transaction.RollbackAsync();
                return Seq<int>();
            }

            heldIds.Add(slotId.Value);
        }

        await transaction.CommitAsync();
        return heldIds.ToSeq();
    }

    public async Task<int> FinalizeWeekAllocationAsync(
        Seq<int> slotIds,
        string employeeId)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        var allocatedCount = await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'ALLOCATED',
                  employee_id = @employeeId,
                  held_until = NULL,
                  updated_at = NOW()
              WHERE id = ANY(@ids)
                AND status = 'HELD'",
            new { ids = slotIds.ToArray(), employeeId },
            transaction);

        await transaction.CommitAsync();
        return allocatedCount;
    }

    public async Task RollbackHeldSlotsAsync(Seq<int> slotIds)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'AVAILABLE',
                  employee_id = NULL,
                  held_until = NULL,
                  updated_at = NOW()
              WHERE id = ANY(@ids)
                AND status = 'HELD'",
            new { ids = slotIds.ToArray() });
    }

    public async Task<int> CleanupExpiredSlotsAsync()
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        return await connection.ExecuteAsync(@"
            UPDATE day_slots
            SET status = 'AVAILABLE',
                employee_id = NULL,
                held_until = NULL,
                updated_at = NOW()
            WHERE status = 'HELD'
              AND held_until < NOW()");
    }

    // ═══════════════════════════════════════════════════════════════════════
    // IDEMPOTENCY OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task<Either<Error, Option<AllocationResult>>> CheckIdempotencyAsync(
        string idempotencyKey,
        string scope)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        // EN: Check if key already exists
        // ES: Verificar si la clave ya existe
        var existingJson = await connection.QueryFirstOrDefaultAsync<string>(
            @"SELECT response_json FROM idempotency_keys
              WHERE scope = @scope AND key = @key",
            new { scope, key = idempotencyKey },
            transaction);

        if (existingJson != null)
        {
            await transaction.CommitAsync();
            var result = JsonSerializer.Deserialize<AllocationResult>(existingJson);
            return Right<Error, Option<AllocationResult>>(Optional(result));
        }

        // EN: Insert new key to claim it
        // ES: Insertar nueva clave para reclamarla
        await connection.ExecuteAsync(
            @"INSERT INTO idempotency_keys (scope, key, status_code, response_json, created_at)
              VALUES (@scope, @key, NULL, NULL, NOW())
              ON CONFLICT (scope, key) DO NOTHING",
            new { scope, key = idempotencyKey },
            transaction);

        await transaction.CommitAsync();
        return Right<Error, Option<AllocationResult>>(None);
    }

    public async Task SaveIdempotencyResultAsync(
        string idempotencyKey,
        AllocationResult result)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            @"UPDATE idempotency_keys
              SET status_code = @statusCode,
                  response_json = @json::text
              WHERE scope = 'alloc-day'
                AND key = @key",
            new
            {
                key = idempotencyKey,
                statusCode = result.Status == "SUCCESS" ? 200 : 409,
                json = JsonSerializer.Serialize(result)
            });
    }

    // ═══════════════════════════════════════════════════════════════════════
    // AUDIT OPERATIONS
    // ═══════════════════════════════════════════════════════════════════════

    public async Task RecordAllocationAuditAsync(
        int slotId,
        string periodId,
        string deptId,
        string employeeId,
        string day,
        string? traceId,
        string? requestId)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            @"INSERT INTO audit_events (trace_id, request_id, type, period_id, dept_id, day, data, created_at)
              VALUES (@traceId, @requestId, @type, @periodId, @deptId, @day, @data, NOW())",
            new
            {
                traceId = traceId ?? "unknown",
                requestId = requestId ?? "unknown",
                type = "allocation.success",
                periodId,
                deptId,
                day,
                data = JsonSerializer.Serialize(new { slotId, employeeId })
            });
    }

    public async Task RecordWeekAllocationAuditAsync(
        Seq<int> slotIds,
        string periodId,
        string deptId,
        string employeeId,
        string startDay,
        string? traceId,
        string? requestId)
    {
        using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await connection.ExecuteAsync(
            @"INSERT INTO audit_events (trace_id, request_id, type, period_id, dept_id, day, data, created_at)
              VALUES (@traceId, @requestId, @type, @periodId, @deptId, @startDay, @data, NOW())",
            new
            {
                traceId = traceId ?? "unknown",
                requestId = requestId ?? "unknown",
                type = "allocation.week_success",
                periodId,
                deptId,
                startDay,
                data = JsonSerializer.Serialize(new { slotIds = slotIds.ToArray(), employeeId })
            });
    }
}
