using System.Diagnostics;
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that implements comprehensive auditing for compliance and security.
/// EN: Records all operations (success and failure) with timing, context, and outcome.
/// EN: Provides audit trail for regulatory compliance, security analysis, and troubleshooting.
///
/// ES: Decorador que implementa auditoría comprehensiva para compliance y seguridad.
/// ES: Registra todas las operaciones (éxito y fallo) con timing, contexto y resultado.
/// ES: Provee audit trail para compliance regulatorio, análisis de seguridad y troubleshooting.
/// </summary>
/// <remarks>
/// Auditing Strategy:
/// - Records ALL operations (not just successful ones)
/// - Captures timing information for performance analysis
/// - Includes correlation IDs for distributed tracing
/// - Structured logging for easy querying and analysis
/// - Non-blocking: audit failures don't fail the operation
///
/// Audit Information Captured:
/// - Operation type (AllocateDay, AllocateWeek, Cleanup)
/// - Request parameters (period, department, employee, date)
/// - Correlation IDs (trace, request, idempotency)
/// - Execution time (milliseconds)
/// - Outcome (success/failure with error details)
/// - Timestamp (UTC)
///
/// Compliance Benefits:
/// - Complete audit trail for regulatory requirements
/// - Non-repudiation (who did what, when)
/// - Security analysis (detect anomalies, abuse patterns)
/// - Performance monitoring (identify slow operations)
/// - Troubleshooting (correlation IDs link related operations)
///
/// Difference from VacationService audit:
/// - VacationService: Records successful allocations in database (transactional)
/// - This decorator: Records all operations in logs (observability, compliance)
/// - Both are needed: database for business data, logs for compliance/security
/// </remarks>
public class AuditingVacationServiceDecorator(
    IVacationService inner,
    ILogger<AuditingVacationServiceDecorator> logger) : IVacationService
{
    /// <summary>
    /// EN: Allocates a single vacation day with comprehensive audit logging.
    /// ES: Asigna un día individual de vacaciones con logging de auditoría comprehensivo.
    /// </summary>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var operationId = Guid.NewGuid().ToString("N");

        // EN: Log operation start
        // ES: Registrar inicio de operación
        logger.LogInformation(
            "AUDIT_START: AllocateDay | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
            "IdempotencyKey={IdempotencyKey} | PeriodId={PeriodId} | DeptId={DeptId} | EmployeeId={EmployeeId} | Day={Day}",
            operationId,
            traceId ?? "none",
            requestId ?? "none",
            idempotencyKey ?? "none",
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex,
            request.Day);

        Either<Error, AllocationResult> result;
        try
        {
            result = await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);
            stopwatch.Stop();

            // EN: Log operation outcome
            // ES: Registrar resultado de operación
            result.IfRight(allocationResult =>
            {
                logger.LogInformation(
                    "AUDIT_SUCCESS: AllocateDay | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                    "Status={Status} | SlotId={SlotId} | Day={Day} | DurationMs={DurationMs}",
                    operationId,
                    traceId ?? "none",
                    requestId ?? "none",
                    allocationResult.Status,
                    allocationResult.SlotId ?? 0,
                    request.Day,
                    stopwatch.ElapsedMilliseconds);
            });

            result.IfLeft(error =>
            {
                logger.LogWarning(
                    "AUDIT_FAILURE: AllocateDay | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                    "ErrorCode={ErrorCode} | ErrorMessage={ErrorMessage} | Day={Day} | DurationMs={DurationMs}",
                    operationId,
                    traceId ?? "none",
                    requestId ?? "none",
                    error.Code,
                    error.Message,
                    request.Day,
                    stopwatch.ElapsedMilliseconds);
            });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // EN: Log unexpected exceptions
            // ES: Registrar excepciones inesperadas
            logger.LogError(
                ex,
                "AUDIT_EXCEPTION: AllocateDay | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                "Day={Day} | DurationMs={DurationMs}",
                operationId,
                traceId ?? "none",
                requestId ?? "none",
                request.Day,
                stopwatch.ElapsedMilliseconds);

            throw; // Re-throw to let ErrorHandlingDecorator handle it
        }

        return result;
    }

    /// <summary>
    /// EN: Allocates a full week (7 consecutive days) with comprehensive audit logging.
    /// ES: Asigna una semana completa (7 días consecutivos) con logging de auditoría comprehensivo.
    /// </summary>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        var stopwatch = Stopwatch.StartNew();
        var operationId = Guid.NewGuid().ToString("N");

        // EN: Log operation start
        // ES: Registrar inicio de operación
        logger.LogInformation(
            "AUDIT_START: AllocateWeek | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
            "PeriodId={PeriodId} | DeptId={DeptId} | EmployeeId={EmployeeId} | StartDay={StartDay}",
            operationId,
            traceId ?? "none",
            requestId ?? "none",
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex,
            request.StartDay);

        Either<Error, WeekAllocationResult> result;
        try
        {
            result = await inner.AllocateWeekAsync(request, traceId, requestId);
            stopwatch.Stop();

            // EN: Log operation outcome
            // ES: Registrar resultado de operación
            result.IfRight(weekResult =>
            {
                var slotIds = weekResult.Slots?.Select(s => (long)s.SlotId).ToList() ?? new List<long>();
                logger.LogInformation(
                    "AUDIT_SUCCESS: AllocateWeek | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                    "Status={Status} | StartDay={StartDay} | SlotCount={SlotCount} | SlotIds={SlotIds} | DurationMs={DurationMs}",
                    operationId,
                    traceId ?? "none",
                    requestId ?? "none",
                    weekResult.Status,
                    request.StartDay,
                    slotIds.Count,
                    string.Join(",", slotIds),
                    stopwatch.ElapsedMilliseconds);
            });

            result.IfLeft(error =>
            {
                logger.LogWarning(
                    "AUDIT_FAILURE: AllocateWeek | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                    "ErrorCode={ErrorCode} | ErrorMessage={ErrorMessage} | StartDay={StartDay} | DurationMs={DurationMs}",
                    operationId,
                    traceId ?? "none",
                    requestId ?? "none",
                    error.Code,
                    error.Message,
                    request.StartDay,
                    stopwatch.ElapsedMilliseconds);
            });
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // EN: Log unexpected exceptions
            // ES: Registrar excepciones inesperadas
            logger.LogError(
                ex,
                "AUDIT_EXCEPTION: AllocateWeek | OperationId={OperationId} | TraceId={TraceId} | RequestId={RequestId} | " +
                "StartDay={StartDay} | DurationMs={DurationMs}",
                operationId,
                traceId ?? "none",
                requestId ?? "none",
                request.StartDay,
                stopwatch.ElapsedMilliseconds);

            throw; // Re-throw to let ErrorHandlingDecorator handle it
        }

        return result;
    }

    /// <summary>
    /// EN: Cleans up expired HELD slots with audit logging.
    /// ES: Limpia slots HELD expirados con logging de auditoría.
    /// </summary>
    public async Task<int> CleanupExpiredAsync()
    {
        var stopwatch = Stopwatch.StartNew();
        var operationId = Guid.NewGuid().ToString("N");

        // EN: Log operation start
        // ES: Registrar inicio de operación
        logger.LogInformation(
            "AUDIT_START: CleanupExpired | OperationId={OperationId}",
            operationId);

        int count;
        try
        {
            count = await inner.CleanupExpiredAsync();
            stopwatch.Stop();

            // EN: Log operation outcome
            // ES: Registrar resultado de operación
            logger.LogInformation(
                "AUDIT_SUCCESS: CleanupExpired | OperationId={OperationId} | " +
                "SlotsReleased={SlotsReleased} | DurationMs={DurationMs}",
                operationId,
                count,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // EN: Log unexpected exceptions
            // ES: Registrar excepciones inesperadas
            logger.LogError(
                ex,
                "AUDIT_EXCEPTION: CleanupExpired | OperationId={OperationId} | DurationMs={DurationMs}",
                operationId,
                stopwatch.ElapsedMilliseconds);

            throw; // Re-throw to let ErrorHandlingDecorator handle it
        }

        return count;
    }
}
