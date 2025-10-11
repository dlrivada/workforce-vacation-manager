using Dapper;
using Microsoft.Extensions.Caching.Distributed;
using Npgsql;
using System.Data;
using System.Text.Json;
using VacationApi.Models;

namespace VacationApi.Services;

/// <summary>
/// EN: Core service for vacation slot allocation with concurrency control
/// EN: Uses PostgreSQL pessimistic locking (FOR UPDATE SKIP LOCKED) to prevent race conditions
/// EN: Implements idempotency for safe request retries
///
/// ES: Servicio core para asignación de slots de vacaciones con control de concurrencia
/// ES: Usa bloqueo pesimista de PostgreSQL (FOR UPDATE SKIP LOCKED) para prevenir condiciones de carrera
/// ES: Implementa idempotencia para reintentos seguros de solicitudes
/// </summary>
public class VacationService
{
    private readonly string _connectionString;
    private readonly IDistributedCache _cache;
    private readonly ILogger<VacationService> _logger;

    public VacationService(
        string connectionString,
        IDistributedCache cache,
        ILogger<VacationService> logger)
    {
        _connectionString = connectionString;
        _cache = cache;
        _logger = logger;
    }

    /// <summary>
    /// EN: Allocates a single vacation day to an employee
    /// EN: This operation is atomic and prevents race conditions using database-level locking
    /// EN: If the same request is retried, the idempotency key ensures the same response
    ///
    /// ES: Asigna un único día de vacaciones a un empleado
    /// ES: Esta operación es atómica y previene condiciones de carrera usando bloqueo a nivel de base de datos
    /// ES: Si la misma solicitud se reintenta, la clave de idempotencia asegura la misma respuesta
    /// </summary>
    /// <param name="request">Allocation request containing period, department, employee, and day</param>
    /// <param name="idempotencyKey">Optional key to prevent duplicate processing on retries</param>
    /// <param name="traceId">Correlation ID for distributed tracing</param>
    /// <param name="requestId">Unique ID for this specific request</param>
    /// <returns>Result indicating success with slot ID or FULL if no slots available</returns>
    public async Task<AllocationResult> AllocateDayAsync(DayRequest request, string? idempotencyKey = null, string? traceId = null, string? requestId = null)
    {
        // EN: Validate request inputs before attempting database operations
        // ES: Validar entradas de solicitud antes de intentar operaciones de base de datos
        var validationResult = ValidateDayRequest(request);
        if (validationResult != null)
        {
            return validationResult;
        }

        // EN: Create dedicated connection for this transaction to ensure isolation
        // ES: Crear conexión dedicada para esta transacción para asegurar aislamiento
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            var effectiveIdempotencyKey = idempotencyKey ?? $"{request.EmployeeIdHex}:{request.Day}";
            var effectiveTraceId = traceId ?? Guid.NewGuid().ToString("N");
            var effectiveRequestId = requestId ?? Guid.NewGuid().ToString("N");

            // EN: Check for existing idempotent result
            // ES: Verificar resultado idempotente existente
            var existingResult = await GetIdempotentResultAsync(connection, transaction, "alloc-day", effectiveIdempotencyKey);
            if (existingResult != null)
            {
                await ((NpgsqlTransaction)transaction).CommitAsync();
                return existingResult;
            }

            await AuditAttemptAsync(connection, transaction, effectiveTraceId, effectiveRequestId, "allocation.attempt", request);

            // EN: Check if employee already has this day allocated
            // ES: Verificar si empleado ya tiene este día asignado
            var existingSlotId = await GetEmployeeAssignedSlotAsync(connection, transaction, request.EmployeeIdHex, request.Day);
            if (existingSlotId != null)
            {
                return await HandleExistingSlotAsync(connection, transaction, effectiveIdempotencyKey, existingSlotId.Value);
            }

            var slotId = await FindAvailableSlotAsync(connection, transaction, request.PeriodIdHex, request.DeptIdHex, request.Day);
            if (slotId == -1)
            {
                return await HandleNoSlotsAvailableAsync(connection, transaction, request, effectiveIdempotencyKey, effectiveTraceId, effectiveRequestId, idempotencyKey);
            }

            return await AllocateSlotToDayAsync(connection, transaction, request, slotId, effectiveIdempotencyKey, effectiveTraceId, effectiveRequestId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing day allocation request");
            await ((NpgsqlTransaction)transaction).RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// EN: Allocates 7 consecutive vacation days (a full week) to an employee
    /// EN: Uses two-phase commit: first mark all days as HELD, then convert to ALLOCATED
    /// EN: If any day is unavailable, the entire week allocation fails atomically
    ///
    /// ES: Asigna 7 días consecutivos de vacaciones (una semana completa) a un empleado
    /// ES: Usa commit en dos fases: primero marcar todos los días como HELD, luego convertir a ALLOCATED
    /// ES: Si cualquier día no está disponible, toda la asignación de semana falla atómicamente
    /// </summary>
    /// <param name="request">Week allocation request containing start day and employee</param>
    /// <param name="traceId">Correlation ID for distributed tracing</param>
    /// <param name="requestId">Unique ID for this specific request</param>
    /// <returns>Result with all 7 slot IDs if successful, or FULL if week not available</returns>
    public async Task<WeekAllocationResult> AllocateWeekAsync(WeekRequest request, string? traceId = null, string? requestId = null)
    {
        // EN: Validate request inputs
        // ES: Validar entradas de solicitud
        var validationResult = ValidateWeekRequest(request, out var startDay);
        if (validationResult != null)
        {
            return validationResult;
        }

        // EN: Generate array of 7 consecutive dates starting from startDay
        // ES: Generar array de 7 fechas consecutivas comenzando desde startDay
        var weekDays = Enumerable.Range(0, 7)
            .Select(offset => startDay.AddDays(offset).ToString("yyyy-MM-dd"))
            .OrderBy(d => d)
            .ToList();

        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // EN: Record week allocation attempt in audit log
            // ES: Registrar intento de asignación de semana en log de auditoría
            await connection.ExecuteAsync(@"
                INSERT INTO audit_events (trace_id, request_id, type, period_id, dept_id, day, data, created_at)
                VALUES (@traceId, @requestId, @type, @periodId, @deptId, @day, @data, NOW())",
                new
                {
                    traceId = traceId ?? Guid.NewGuid().ToString("N"),
                    requestId = requestId ?? Guid.NewGuid().ToString("N"),
                    type = "allocation.attempt",
                    periodId = request.PeriodIdHex,
                    deptId = request.DeptIdHex,
                    day = weekDays[0],
                    data = JsonSerializer.Serialize(new { kind = "week", days = weekDays, employeeId = request.EmployeeIdHex })
                },
                transaction);

            var heldIds = new List<long>();

            // EN: Phase 1: Temporarily reserve all 7 days as HELD
            // EN: HELD status expires after 60 seconds as a safety mechanism
            // EN: This prevents partial week allocations if process crashes mid-way
            // ES: Fase 1: Reservar temporalmente los 7 días como HELD
            // ES: El estado HELD expira después de 60 segundos como mecanismo de seguridad
            // ES: Esto previene asignaciones de semana parciales si el proceso falla a mitad de camino
            foreach (var day in weekDays)
            {
                var slotId = await FindAvailableSlotAsync(connection, transaction, request.PeriodIdHex, request.DeptIdHex, day);

                // EN: If any single day is unavailable, rollback entire week
                // ES: Si cualquier día individual no está disponible, revertir semana completa
                if (slotId == -1)
                {
                    await ((NpgsqlTransaction)transaction).RollbackAsync();
                    return new WeekAllocationResult(false, "FULL", request.StartDay);
                }

                // EN: Mark as HELD temporarily (60 second timeout)
                // ES: Marcar como HELD temporalmente (timeout de 60 segundos)
                var updated = await connection.ExecuteAsync(@"
                    UPDATE day_slots
                    SET status = 'HELD',
                        employee_id = @employeeId,
                        held_until = NOW() + INTERVAL '1 minute',
                        updated_at = NOW()
                    WHERE id = @slotId
                      AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW()))",
                    new { slotId, employeeId = request.EmployeeIdHex },
                    transaction);

                if (updated == 0)
                {
                    await ((NpgsqlTransaction)transaction).RollbackAsync();
                    return new WeekAllocationResult(false, "FULL", request.StartDay);
                }

                heldIds.Add(slotId);
            }

            // EN: Phase 2: Convert all HELD slots to final ALLOCATED state atomically
            // EN: This ensures all 7 days succeed together or fail together
            // ES: Fase 2: Convertir todos los slots HELD a estado final ALLOCATED atómicamente
            // ES: Esto asegura que los 7 días tengan éxito juntos o fallen juntos
            var allocatedCount = await connection.ExecuteAsync(@"
                UPDATE day_slots
                SET status = 'ALLOCATED',
                    held_until = NULL,
                    updated_at = NOW()
                WHERE id = ANY(@ids)
                  AND status = 'HELD'
                  AND employee_id = @employeeId",
                new { ids = heldIds.ToArray(), employeeId = request.EmployeeIdHex },
                transaction);

            // EN: Verify all 7 slots were successfully converted
            // ES: Verificar que los 7 slots fueron convertidos exitosamente
            if (allocatedCount != heldIds.Count)
            {
                await ((NpgsqlTransaction)transaction).RollbackAsync();
                return new WeekAllocationResult(false, "FULL", request.StartDay);
            }

            var slots = heldIds.Select((id, index) => new WeekSlot(weekDays[index], id)).ToList();
            var result = new WeekAllocationResult(true, "SUCCESS", request.StartDay, slots);

            // EN: Record successful week allocation in audit log
            // ES: Registrar asignación de semana exitosa en log de auditoría
            await connection.ExecuteAsync(@"
                INSERT INTO audit_events (trace_id, request_id, type, period_id, dept_id, day, data, created_at)
                VALUES (@traceId, @requestId, @type, @periodId, @deptId, @day, @data, NOW())",
                new
                {
                    traceId = traceId ?? Guid.NewGuid().ToString("N"),
                    requestId = requestId ?? Guid.NewGuid().ToString("N"),
                    type = "allocation.result",
                    periodId = request.PeriodIdHex,
                    deptId = request.DeptIdHex,
                    day = weekDays[0],
                    data = JsonSerializer.Serialize(result)
                },
                transaction);

            await ((NpgsqlTransaction)transaction).CommitAsync();

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing week allocation request");
            await ((NpgsqlTransaction)transaction).RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// EN: Finds an available slot using PostgreSQL pessimistic locking
    /// EN: FOR UPDATE SKIP LOCKED is critical for preventing race conditions:
    /// EN: - FOR UPDATE locks the selected row until transaction completes
    /// EN: - SKIP LOCKED makes other requests skip this row and try the next slot
    /// EN: Without this, two concurrent requests could read the same slot as available
    ///
    /// ES: Busca un slot disponible usando bloqueo pesimista de PostgreSQL
    /// ES: FOR UPDATE SKIP LOCKED es crítico para prevenir condiciones de carrera:
    /// ES: - FOR UPDATE bloquea la fila seleccionada hasta que la transacción complete
    /// ES: - SKIP LOCKED hace que otras solicitudes salten esta fila e intenten el siguiente slot
    /// ES: Sin esto, dos solicitudes concurrentes podrían leer el mismo slot como disponible
    /// </summary>
    private static async Task<long> FindAvailableSlotAsync(NpgsqlConnection connection, IDbTransaction transaction, string periodId, string deptId, string day)
    {
        var slotId = await connection.QueryFirstOrDefaultAsync<long?>(@"
            SELECT id FROM day_slots
            WHERE period_id = @periodId
              AND dept_id = @deptId
              AND day = @day
              AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW()))
            ORDER BY slot_no
            LIMIT 1
            FOR UPDATE SKIP LOCKED",
            new { periodId, deptId, day },
            transaction);

        return slotId ?? -1;
    }

    /// <summary>
    /// EN: Checks if employee already has this day allocated
    /// EN: Provides additional idempotency protection at business logic level
    /// ES: Verifica si el empleado ya tiene este día asignado
    /// ES: Provee protección de idempotencia adicional a nivel de lógica de negocio
    /// </summary>
    private static async Task<long?> GetEmployeeAssignedSlotAsync(NpgsqlConnection connection, IDbTransaction transaction, string employeeId, string day)
    {
        return await connection.QueryFirstOrDefaultAsync<long?>(@"
            SELECT id FROM day_slots
            WHERE employee_id = @employeeId
              AND day = @day
              AND status = 'ALLOCATED'",
            new { employeeId, day },
            transaction);
    }

    /// <summary>
    /// EN: Retrieves cached result for idempotent request handling
    /// EN: If same idempotency key is used, return cached result without re-processing
    /// ES: Recupera resultado en caché para manejo de solicitudes idempotentes
    /// ES: Si se usa la misma clave de idempotencia, retornar resultado en caché sin re-procesar
    /// </summary>
    private static async Task<AllocationResult?> GetIdempotentResultAsync(NpgsqlConnection connection, IDbTransaction transaction, string scope, string key)
    {
        var json = await connection.QueryFirstOrDefaultAsync<string>(@"
            SELECT response_json FROM idempotency_keys
            WHERE scope = @scope AND key = @key",
            new { scope, key },
            transaction);

        if (json == null) return null;

        return JsonSerializer.Deserialize<AllocationResult>(json);
    }

    /// <summary>
    /// EN: Saves allocation result for idempotency
    /// EN: Uses ON CONFLICT DO NOTHING to handle race condition if two requests with same key arrive
    /// ES: Guarda resultado de asignación para idempotencia
    /// ES: Usa ON CONFLICT DO NOTHING para manejar condición de carrera si dos solicitudes con misma clave llegan
    /// </summary>
    private static async Task SaveIdempotencyResultAsync(NpgsqlConnection connection, IDbTransaction transaction, string scope, string key, int statusCode, AllocationResult result)
    {
        await connection.ExecuteAsync(@"
            INSERT INTO idempotency_keys (scope, key, status_code, response_json, created_at)
            VALUES (@scope, @key, @statusCode, @json::text, NOW())
            ON CONFLICT (scope, key) DO NOTHING",
            new
            {
                scope,
                key,
                statusCode,
                json = JsonSerializer.Serialize(result)
            },
            transaction);
    }

    /// <summary>
    /// EN: Records allocation attempt in audit trail for debugging and compliance
    /// ES: Registra intento de asignación en registro de auditoría para depuración y cumplimiento
    /// </summary>
    private static async Task AuditAttemptAsync(NpgsqlConnection connection, IDbTransaction transaction, string traceId, string requestId, string type, object request)
    {
        await connection.ExecuteAsync(@"
            INSERT INTO audit_events (trace_id, request_id, type, data, created_at)
            VALUES (@traceId, @requestId, @type, @data::text, NOW())",
            new
            {
                traceId,
                requestId,
                type,
                data = JsonSerializer.Serialize(request)
            },
            transaction);
    }

    /// <summary>
    /// EN: Records allocation result in audit trail
    /// ES: Registra resultado de asignación en registro de auditoría
    /// </summary>
    private static async Task AuditResultAsync(NpgsqlConnection connection, IDbTransaction transaction, string traceId, string requestId, string type, object request, object result)
    {
        await connection.ExecuteAsync(@"
            INSERT INTO audit_events (trace_id, request_id, type, data, created_at)
            VALUES (@traceId, @requestId, @type, @data::text, NOW())",
            new
            {
                traceId,
                requestId,
                type,
                data = JsonSerializer.Serialize(new { request, result })
            },
            transaction);
    }

    /// <summary>
    /// EN: Cleanup job to release expired HELD slots back to AVAILABLE
    /// EN: This is a safety mechanism in case process crashes during week allocation
    /// ES: Trabajo de limpieza para liberar slots HELD expirados de vuelta a AVAILABLE
    /// ES: Este es un mecanismo de seguridad en caso de que el proceso falle durante asignación de semana
    /// </summary>
    public async Task<int> CleanupExpiredAsync()
    {
        using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();

        var deleted = await connection.ExecuteAsync(@"
            UPDATE day_slots
            SET status = 'AVAILABLE',
                employee_id = NULL,
                held_until = NULL,
                updated_at = NOW()
            WHERE status = 'HELD'
              AND held_until < NOW()");

        return deleted;
    }

    /// <summary>
    /// EN: Validates day allocation request
    /// ES: Valida solicitud de asignación de día
    /// </summary>
    private static AllocationResult? ValidateDayRequest(DayRequest request)
    {
        if (!DateTime.TryParseExact(request.Day, "yyyy-MM-dd", null,
            System.Globalization.DateTimeStyles.None, out var day))
        {
            return new AllocationResult(false, "INVALID_DATE");
        }

        if (day.Year < 2000 || day.Year > 2100)
        {
            return new AllocationResult(false, "INVALID_DATE");
        }

        if (!IsValidGuid(request.PeriodIdHex) ||
            !IsValidGuid(request.DeptIdHex) ||
            !IsValidGuid(request.EmployeeIdHex))
        {
            return new AllocationResult(false, "INVALID_ID");
        }

        return null;
    }

    /// <summary>
    /// EN: Validates week allocation request
    /// ES: Valida solicitud de asignación de semana
    /// </summary>
    private static WeekAllocationResult? ValidateWeekRequest(WeekRequest request, out DateTime startDay)
    {
        startDay = DateTime.MinValue;

        if (!DateTime.TryParseExact(request.StartDay, "yyyy-MM-dd", null,
            System.Globalization.DateTimeStyles.None, out startDay))
        {
            return new WeekAllocationResult(false, "INVALID_DATE");
        }

        if (!IsValidGuid(request.PeriodIdHex) ||
            !IsValidGuid(request.DeptIdHex) ||
            !IsValidGuid(request.EmployeeIdHex))
        {
            return new WeekAllocationResult(false, "INVALID_ID");
        }

        return null;
    }

    /// <summary>
    /// EN: Handles case where employee already has slot for this day
    /// ES: Maneja el caso donde el empleado ya tiene slot para este día
    /// </summary>
    private static async Task<AllocationResult> HandleExistingSlotAsync(
        NpgsqlConnection connection,
        IDbTransaction transaction,
        string idempotencyKey,
        long slotId)
    {
        var result = new AllocationResult(true, "SUCCESS", slotId);
        await SaveIdempotencyResultAsync(connection, transaction, "alloc-day", idempotencyKey, 200, result);
        await ((NpgsqlTransaction)transaction).CommitAsync();
        return result;
    }

    /// <summary>
    /// EN: Handles case where no slots are available for the requested day
    /// ES: Maneja el caso donde no hay slots disponibles para el día solicitado
    /// </summary>
    private static async Task<AllocationResult> HandleNoSlotsAvailableAsync(
        NpgsqlConnection connection,
        IDbTransaction transaction,
        DayRequest request,
        string effectiveIdempotencyKey,
        string traceId,
        string requestId,
        string? originalIdempotencyKey)
    {
        var fullResult = new AllocationResult(false, "FULL");

        if (!string.IsNullOrEmpty(originalIdempotencyKey))
        {
            await SaveIdempotencyResultAsync(connection, transaction, "alloc-day", effectiveIdempotencyKey, 409, fullResult);
        }

        await AuditResultAsync(connection, transaction, traceId, requestId, "allocation.result", request, fullResult);
        await ((NpgsqlTransaction)transaction).CommitAsync();
        return fullResult;
    }

    /// <summary>
    /// EN: Allocates a specific slot to a day with atomic update
    /// ES: Asigna un slot específico a un día con actualización atómica
    /// </summary>
    private static async Task<AllocationResult> AllocateSlotToDayAsync(
        NpgsqlConnection connection,
        IDbTransaction transaction,
        DayRequest request,
        long slotId,
        string idempotencyKey,
        string traceId,
        string requestId)
    {
        var updated = await connection.ExecuteAsync(@"
            UPDATE day_slots
            SET status = 'ALLOCATED',
                employee_id = @employeeId,
                held_until = NULL,
                updated_at = NOW()
            WHERE id = @slotId
              AND (status = 'AVAILABLE' OR (status = 'HELD' AND held_until < NOW()))",
            new { slotId, employeeId = request.EmployeeIdHex },
            transaction);

        if (updated == 0)
        {
            await ((NpgsqlTransaction)transaction).RollbackAsync();
            return new AllocationResult(false, "FULL");
        }

        var result = new AllocationResult(true, "SUCCESS", slotId);
        await SaveIdempotencyResultAsync(connection, transaction, "alloc-day", idempotencyKey, 200, result);
        await AuditResultAsync(connection, transaction, traceId, requestId, "allocation.result", request, result);
        await ((NpgsqlTransaction)transaction).CommitAsync();

        return result;
    }

    /// <summary>
    /// EN: Validates hex string format for UUID storage (32 character hex)
    /// ES: Valida formato de string hex para almacenamiento de UUID (hex de 32 caracteres)
    /// </summary>
    private static bool IsValidGuid(string hex)
    {
        return !string.IsNullOrWhiteSpace(hex) && hex.Length == 32 && hex.All(c => "0123456789abcdefABCDEF".Contains(c));
    }
}
