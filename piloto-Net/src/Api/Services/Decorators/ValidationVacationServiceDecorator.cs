using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that implements cross-cutting validation concerns not covered by domain validation.
/// EN: Validates input sanitization, length constraints, and security concerns.
/// EN: Positioned early in the decorator chain to fail fast on invalid inputs.
///
/// ES: Decorador que implementa validaciones cross-cutting no cubiertas por validación de dominio.
/// ES: Valida sanitización de inputs, restricciones de longitud y aspectos de seguridad.
/// ES: Posicionado temprano en la cadena de decoradores para fallar rápido en inputs inválidos.
/// </summary>
/// <remarks>
/// Validation Strategy:
/// - Domain validation (RequestValidation): Validates business rules (hex format, date range)
/// - This decorator: Validates cross-cutting concerns (null safety, length limits, injection prevention)
///
/// Security Validations:
/// - Prevents SQL injection by limiting string lengths
/// - Prevents denial of service via excessively long inputs
/// - Ensures no null or whitespace-only IDs
/// - Validates idempotency keys are reasonable length
///
/// Why separate from RequestValidation:
/// - RequestValidation is pure domain logic (format, business rules)
/// - This decorator handles infrastructure concerns (security, performance)
/// - Allows testing domain logic independently from security constraints
/// </remarks>
public class ValidationVacationServiceDecorator(
    IVacationService inner,
    ILogger<ValidationVacationServiceDecorator> logger) : IVacationService
{
    // EN: Maximum length for ID fields (MongoDB hex IDs are 32 chars, allow some buffer)
    // ES: Longitud máxima para campos de ID (IDs hex de MongoDB son 32 caracteres, permitir margen)
    private const int MaxIdLength = 64;

    // EN: Maximum length for date strings (YYYY-MM-DD is 10 chars, allow buffer for ISO formats)
    // ES: Longitud máxima para strings de fecha (YYYY-MM-DD es 10 caracteres, permitir margen para formatos ISO)
    private const int MaxDateLength = 32;

    // EN: Maximum length for idempotency keys (UUIDs are typically 36 chars)
    // ES: Longitud máxima para claves de idempotencia (UUIDs son típicamente 36 caracteres)
    private const int MaxIdempotencyKeyLength = 128;

    // EN: Maximum length for trace/request IDs (typically UUIDs or similar)
    // ES: Longitud máxima para IDs de trace/request (típicamente UUIDs o similar)
    private const int MaxTraceIdLength = 128;

    /// <summary>
    /// EN: Allocates a single vacation day with cross-cutting validation.
    /// ES: Asigna un día individual de vacaciones con validación cross-cutting.
    /// </summary>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        // EN: Validate request object is not null
        // ES: Validar que el objeto request no sea nulo
        if (request == null)
        {
            logger.LogWarning("Received null DayRequest");
            return VacationError.InvalidId;
        }

        // EN: Validate ID fields are not null/empty and within length limits
        // ES: Validar que campos de ID no sean nulos/vacíos y estén dentro de límites de longitud
        var idValidation = ValidateIdFields(
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex);

        if (idValidation.IsLeft)
        {
            logger.LogWarning(
                "ID validation failed for day request: PeriodId={PeriodId}, DeptId={DeptId}, EmployeeId={EmployeeId}",
                request.PeriodIdHex?.Length ?? 0,
                request.DeptIdHex?.Length ?? 0,
                request.EmployeeIdHex?.Length ?? 0);
            return idValidation.Map(_ => new AllocationResult(false, "INVALID"));
        }

        // EN: Validate day field
        // ES: Validar campo de día
        var dayValidation = ValidateDateField(request.Day);
        if (dayValidation.IsLeft)
        {
            logger.LogWarning("Day validation failed: {Day}", request.Day);
            return dayValidation.Map(_ => new AllocationResult(false, "INVALID"));
        }

        // EN: Validate optional parameters
        // ES: Validar parámetros opcionales
        if (!ValidateOptionalParameter(idempotencyKey, MaxIdempotencyKeyLength))
        {
            logger.LogWarning("Invalid idempotency key length: {Length}", idempotencyKey?.Length ?? 0);
            return VacationError.InvalidId;
        }

        if (!ValidateOptionalParameter(traceId, MaxTraceIdLength))
        {
            logger.LogWarning("Invalid trace ID length: {Length}", traceId?.Length ?? 0);
            return VacationError.InvalidId;
        }

        if (!ValidateOptionalParameter(requestId, MaxTraceIdLength))
        {
            logger.LogWarning("Invalid request ID length: {Length}", requestId?.Length ?? 0);
            return VacationError.InvalidId;
        }

        // EN: All cross-cutting validations passed, delegate to inner service
        // ES: Todas las validaciones cross-cutting pasaron, delegar al servicio interno
        return await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);
    }

    /// <summary>
    /// EN: Allocates a full week (7 consecutive days) with cross-cutting validation.
    /// ES: Asigna una semana completa (7 días consecutivos) con validación cross-cutting.
    /// </summary>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        // EN: Validate request object is not null
        // ES: Validar que el objeto request no sea nulo
        if (request == null)
        {
            logger.LogWarning("Received null WeekRequest");
            return VacationError.InvalidId;
        }

        // EN: Validate ID fields
        // ES: Validar campos de ID
        var idValidation = ValidateIdFields(
            request.PeriodIdHex,
            request.DeptIdHex,
            request.EmployeeIdHex);

        if (idValidation.IsLeft)
        {
            logger.LogWarning(
                "ID validation failed for week request: PeriodId={PeriodId}, DeptId={DeptId}, EmployeeId={EmployeeId}",
                request.PeriodIdHex?.Length ?? 0,
                request.DeptIdHex?.Length ?? 0,
                request.EmployeeIdHex?.Length ?? 0);
            return idValidation.Map(_ => new WeekAllocationResult(false, "INVALID", request.StartDay, null));
        }

        // EN: Validate start day field
        // ES: Validar campo de día de inicio
        var dayValidation = ValidateDateField(request.StartDay);
        if (dayValidation.IsLeft)
        {
            logger.LogWarning("StartDay validation failed: {StartDay}", request.StartDay);
            return dayValidation.Map(_ => new WeekAllocationResult(false, "INVALID", request.StartDay, null));
        }

        // EN: Validate optional parameters
        // ES: Validar parámetros opcionales
        if (!ValidateOptionalParameter(traceId, MaxTraceIdLength))
        {
            logger.LogWarning("Invalid trace ID length: {Length}", traceId?.Length ?? 0);
            return VacationError.InvalidId;
        }

        if (!ValidateOptionalParameter(requestId, MaxTraceIdLength))
        {
            logger.LogWarning("Invalid request ID length: {Length}", requestId?.Length ?? 0);
            return VacationError.InvalidId;
        }

        // EN: All cross-cutting validations passed, delegate to inner service
        // ES: Todas las validaciones cross-cutting pasaron, delegar al servicio interno
        return await inner.AllocateWeekAsync(request, traceId, requestId);
    }

    /// <summary>
    /// EN: Cleans up expired HELD slots. No validation needed for this operation.
    /// ES: Limpia slots HELD expirados. No se necesita validación para esta operación.
    /// </summary>
    public async Task<int> CleanupExpiredAsync() =>
        await inner.CleanupExpiredAsync();

    /// <summary>
    /// EN: Validates that required ID fields are not null/empty/whitespace and within length limits.
    /// EN: Prevents SQL injection and DoS attacks via excessively long strings.
    ///
    /// ES: Valida que los campos de ID requeridos no sean nulos/vacíos/espacios y estén dentro de límites de longitud.
    /// ES: Previene inyección SQL y ataques DoS vía strings excesivamente largos.
    /// </summary>
    private static Either<Error, Unit> ValidateIdFields(string periodId, string deptId, string employeeId)
    {
        if (string.IsNullOrWhiteSpace(periodId) || periodId.Length > MaxIdLength)
            return VacationError.InvalidId;

        if (string.IsNullOrWhiteSpace(deptId) || deptId.Length > MaxIdLength)
            return VacationError.InvalidId;

        if (string.IsNullOrWhiteSpace(employeeId) || employeeId.Length > MaxIdLength)
            return VacationError.InvalidId;

        return LanguageExt.Prelude.unit;
    }

    /// <summary>
    /// EN: Validates that date field is not null/empty/whitespace, within length limits, and parseable as a valid date.
    /// ES: Valida que el campo de fecha no sea nulo/vacío/espacios, esté dentro de límites de longitud, y sea parseable como fecha válida.
    /// </summary>
    private static Either<Error, Unit> ValidateDateField(string day)
    {
        if (string.IsNullOrWhiteSpace(day) || day.Length > MaxDateLength)
            return VacationError.InvalidDate;

        // EN: Validate date format - must be parseable as DateTime
        // ES: Validar formato de fecha - debe ser parseable como DateTime
        if (!DateTime.TryParse(day, out var parsedDate))
            return VacationError.InvalidDate;

        // EN: Validate date is within reasonable range (2000-2100)
        // ES: Validar que la fecha esté en un rango razonable (2000-2100)
        if (parsedDate.Year < 2000 || parsedDate.Year > 2100)
            return VacationError.InvalidDate;

        return LanguageExt.Prelude.unit;
    }

    /// <summary>
    /// EN: Validates optional parameters (null is allowed, but if provided must be within length limits).
    /// ES: Valida parámetros opcionales (nulo está permitido, pero si se provee debe estar dentro de límites de longitud).
    /// </summary>
    private static bool ValidateOptionalParameter(string? parameter, int maxLength)
    {
        // EN: Null is valid for optional parameters
        // ES: Nulo es válido para parámetros opcionales
        if (parameter == null)
            return true;

        // EN: Empty string is also valid (treated as null)
        // ES: String vacío también es válido (tratado como nulo)
        if (parameter.Length == 0)
            return true;

        // EN: Whitespace-only strings are invalid
        // ES: Strings solo con espacios son inválidos
        if (string.IsNullOrWhiteSpace(parameter))
            return false;

        // EN: Must be within length limit
        // ES: Debe estar dentro del límite de longitud
        return parameter.Length <= maxLength;
    }
}
