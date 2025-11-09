using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using LanguageExt;
using VacationApi.Hypermedia;

namespace VacationApi.Models;

/// <summary>
/// EN: Request for allocating a single vacation day
/// EN: Uses hex-encoded UUIDs for compatibility with Node.js API
/// ES: Solicitud para asignar un único día de vacaciones
/// ES: Usa UUIDs codificados en hex para compatibilidad con API de Node.js
/// </summary>
/// <param name="PeriodIdHex">EN: Vacation period UUID (32-char hex) / ES: UUID de período de vacaciones (hex 32 chars)</param>
/// <param name="DeptIdHex">EN: Department UUID (32-char hex) / ES: UUID de departamento (hex 32 chars)</param>
/// <param name="EmployeeIdHex">EN: Employee UUID (32-char hex) / ES: UUID de empleado (hex 32 chars)</param>
/// <param name="Day">EN: Date in ISO format (YYYY-MM-DD) / ES: Fecha en formato ISO (YYYY-MM-DD)</param>
public record DayRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string Day);

/// <summary>
/// EN: Request for allocating a full week (7 consecutive days)
/// EN: Property names match Node.js API for cross-platform compatibility
/// ES: Solicitud para asignar una semana completa (7 días consecutivos)
/// ES: Nombres de propiedades coinciden con API de Node.js para compatibilidad multi-plataforma
/// </summary>
/// <param name="PeriodIdHex">EN: Vacation period UUID / ES: UUID de período de vacaciones</param>
/// <param name="DeptIdHex">EN: Department UUID / ES: UUID de departamento</param>
/// <param name="EmployeeIdHex">EN: Employee UUID / ES: UUID de empleado</param>
/// <param name="StartDay">EN: First day of week in ISO format / ES: Primer día de semana en formato ISO</param>
public record WeekRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string StartDay);

/// <summary>
/// EN: Response for day allocation request
/// EN: Format matches Node.js API exactly for API contract compatibility
/// ES: Respuesta para solicitud de asignación de día
/// ES: Formato coincide exactamente con API de Node.js para compatibilidad de contrato de API
/// </summary>
/// <param name="Status">EN: "SUCCESS" if allocated, "FULL" if no slots / ES: "SUCCESS" si asignado, "FULL" si no hay slots</param>
/// <param name="Day">EN: Requested day (echoed back) / ES: Día solicitado (devuelto)</param>
/// <param name="SlotId">EN: Allocated slot ID (null if FULL) / ES: ID de slot asignado (null si FULL)</param>
public record DayResponse(
    string Status,
    string Day,
    long? SlotId = null);

/// <summary>
/// EN: Response for week allocation request
/// EN: Contains all 7 slot IDs if successful
/// ES: Respuesta para solicitud de asignación de semana
/// ES: Contiene los 7 IDs de slot si exitoso
/// </summary>
/// <param name="Status">EN: "SUCCESS" or "FULL" / ES: "SUCCESS" o "FULL"</param>
/// <param name="StartDay">EN: First day of week / ES: Primer día de semana</param>
/// <param name="Slots">EN: List of 7 day-slot pairs (null if FULL) / ES: Lista de 7 pares día-slot (null si FULL)</param>
public record WeekResponse(
    string Status,
    string StartDay,
    List<DaySlotInfo>? Slots = null);

/// <summary>
/// EN: Single day-slot allocation info for week response
/// ES: Información de asignación día-slot individual para respuesta de semana
/// </summary>
/// <param name="Day">EN: Date in ISO format / ES: Fecha en formato ISO</param>
/// <param name="SlotId">EN: Allocated slot database ID / ES: ID de base de datos del slot asignado</param>
public record DaySlotInfo(string Day, long SlotId);

/// <summary>
/// EN: Internal result model for day allocation processing
/// EN: Used for business logic flow and idempotency caching
/// ES: Modelo de resultado interno para procesamiento de asignación de día
/// ES: Usado para flujo de lógica de negocio y caché de idempotencia
/// </summary>
/// <param name="Success">EN: True if allocation succeeded / ES: True si asignación tuvo éxito</param>
/// <param name="Status">EN: Status code ("SUCCESS", "FULL", etc.) / ES: Código de estado ("SUCCESS", "FULL", etc.)</param>
/// <param name="SlotId">EN: Allocated slot ID / ES: ID de slot asignado</param>
/// <param name="Message">EN: Optional error/info message / ES: Mensaje de error/info opcional</param>
/// <param name="AllocatedSlots">EN: For week allocations / ES: Para asignaciones de semana</param>
public record AllocationResult(
    bool Success,
    string Status,
    long? SlotId = null,
    string? Message = null,
    List<DaySlotInfo>? AllocatedSlots = null);

/// <summary>
/// EN: Internal result model for week allocation processing
/// ES: Modelo de resultado interno para procesamiento de asignación de semana
/// </summary>
/// <param name="Success">EN: True if all 7 days allocated / ES: True si los 7 días fueron asignados</param>
/// <param name="Status">EN: "SUCCESS" or "FULL" / ES: "SUCCESS" o "FULL"</param>
/// <param name="StartDay">EN: First day of week / ES: Primer día de semana</param>
/// <param name="Slots">EN: All 7 allocated slots / ES: Los 7 slots asignados</param>
public record WeekAllocationResult(
    bool Success,
    string Status,
    string? StartDay = null,
    List<WeekSlot>? Slots = null);

/// <summary>
/// EN: Single slot in week allocation result
/// ES: Slot individual en resultado de asignación de semana
/// </summary>
public record WeekSlot(string Day, long SlotId);

/// <summary>
/// EN: Health check endpoint response
/// EN: Used by load balancers and monitoring systems
/// ES: Respuesta de endpoint de verificación de salud
/// ES: Usado por balanceadores de carga y sistemas de monitoreo
/// </summary>
/// <param name="Ok">EN: Service is healthy / ES: Servicio está saludable</param>
/// <param name="Timestamp">EN: Current server time / ES: Hora actual del servidor</param>
public record HealthResponse(bool Ok, DateTimeOffset Timestamp);

/// <summary>
/// EN: Response from expired HELD slot cleanup job
/// ES: Respuesta del trabajo de limpieza de slots HELD expirados
/// </summary>
/// <param name="Deleted">EN: Number of expired slots released / ES: Número de slots expirados liberados</param>
public record CleanupResponse(int Deleted);

/// <summary>
/// EN: Standard error response payload for API errors
/// ES: Payload estándar de error para la API
/// </summary>
/// <param name="ErrorCode">EN: Machine readable code / ES: Código legible por máquinas</param>
/// <param name="Message">EN: Human readable description / ES: Descripción legible por humanos</param>
public record ErrorResponse(string ErrorCode, string Message);

/// <summary>
/// EN: Response payload for admin bootstrap endpoint
/// ES: Payload de respuesta para endpoint de bootstrap admin
/// </summary>
/// <param name="Success">EN: Indicates success / ES: Indica éxito</param>
/// <param name="RowsAffected">EN: Total rows updated / ES: Total de filas actualizadas</param>
/// <param name="Message">EN: Summary message / ES: Mensaje resumen</param>
public record BootstrapResponse(bool Success, int RowsAffected, string Message);

/// <summary>
/// EN: Standardized transport for allocation headers
/// ES: Transporte estandarizado para los headers de asignación
/// </summary>
/// <param name="IdempotencyKey">EN: Optional idempotency key / ES: Clave de idempotencia opcional</param>
/// <param name="TraceId">EN: Correlation trace identifier / ES: Identificador de traza de correlación</param>
/// <param name="RequestId">EN: Correlation request identifier / ES: Identificador de solicitud de correlación</param>
public record AllocationHeaders(string? IdempotencyKey, string TraceId, string RequestId);

/// <summary>
/// EN: Query parameters for day allocations lookup
/// ES: Parámetros de consulta para búsqueda de asignaciones diarias
/// </summary>
public record DayAllocationsRequest(
    [Required] string Day,
    [Required] string DeptIdHex);

/// <summary>
/// EN: Slot entry in day allocations response
/// ES: Entrada de slot en la respuesta de asignaciones diarias
/// </summary>
public record DayAllocationSlotResponse(int SlotNo, string? EmployeeId, string Status);

/// <summary>
/// EN: Response payload for day allocations lookup
/// ES: Payload de respuesta para búsqueda de asignaciones diarias
/// </summary>
public record DayAllocationsResponse(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<DayAllocationSlotResponse> Slots);

/// <summary>
/// EN: Query parameters for duplicates check
/// ES: Parámetros de consulta para chequeo de duplicados
/// </summary>
public record CheckDuplicatesRequest(string? DeptIdHex = null);

/// <summary>
/// EN: Duplicate allocation entry in response
/// ES: Entrada de asignación duplicada en respuesta
/// </summary>
public record DuplicateAllocationResponse(string EmployeeId, string Day, int Count);

/// <summary>
/// EN: Response payload for duplicates check
/// ES: Payload de respuesta para chequeo de duplicados
/// </summary>
public record DuplicatesResponse(
    int DuplicatesFound,
    List<DuplicateAllocationResponse> Duplicates);

/// <summary>
/// EN: Query parameters for audit trail lookup
/// ES: Parámetros de consulta para auditoría
/// </summary>
public record AuditTrailRequest(
    string? CorrelationId = null,
    string? Day = null,
    int Limit = 50);

/// <summary>
/// EN: Audit event entry in response
/// ES: Entrada de evento de auditoría en respuesta
/// </summary>
public record AuditEventResponse(
    string TraceId,
    string RequestId,
    string EventType,
    JsonElement Data,
    DateTime CreatedAt);

/// <summary>
/// EN: Response payload for audit trail lookup
/// ES: Payload de respuesta para auditoría
/// </summary>
public record AuditTrailResponse(
    int Count,
    List<AuditEventResponse> Events);

/// <summary>
/// EN: Query parameters for constraints check
/// ES: Parámetros de consulta para chequeo de restricciones
/// </summary>
public record CheckConstraintsRequest(string? DeptIdHex = null);

/// <summary>
/// EN: Constraint violation entry in response
/// ES: Entrada de violación de restricción en respuesta
/// </summary>
public record ConstraintViolationResponse(string Day, int Allocated, int Max, int Excess);

/// <summary>
/// EN: Response payload for constraints check
/// ES: Payload de respuesta para chequeo de restricciones
/// </summary>
public record ConstraintsResponse(
    int ViolationsFound,
    List<ConstraintViolationResponse> Violations);

/// <summary>
/// EN: Response payload for system stats lookup
/// ES: Payload de respuesta para estadísticas del sistema
/// </summary>
public record SystemStatsResponse(
    SlotStatsResponse Slots,
    AuditStatsResponse Audit);

/// <summary>
/// EN: Slot stats response
/// ES: Respuesta con estadísticas de slots
/// </summary>
public record SlotStatsResponse(int Total, int Allocated, int Available, double UtilizationPercent);

/// <summary>
/// EN: Audit stats response
/// ES: Respuesta con estadísticas de auditoría
/// </summary>
public record AuditStatsResponse(int TotalEvents);

// ================== HATEOAS-enabled DTOs ==================

/// <summary>
/// EN: HATEOAS-enabled response for day allocation request
/// ES: Respuesta habilitada con HATEOAS para solicitud de asignación de día
/// </summary>
public record DayResponseWithLinks(
    string Status,
    string Day,
    Option<long> SlotId,
    Seq<Link> Links) : IHypermediaResource;

/// <summary>
/// EN: HATEOAS-enabled response for week allocation request
/// ES: Respuesta habilitada con HATEOAS para solicitud de asignación de semana
/// </summary>
public record WeekResponseWithLinks(
    string Status,
    string StartDay,
    Option<Seq<DaySlotInfo>> Slots,
    Seq<Link> Links) : IHypermediaResource;

/// <summary>
/// EN: HATEOAS-enabled response for day allocations query
/// ES: Respuesta habilitada con HATEOAS para consulta de asignaciones diarias
/// </summary>
public record DayAllocationsResponseWithLinks(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<DayAllocationSlotResponse> Slots,
    Seq<Link> Links) : IHypermediaResource;

/// <summary>
/// EN: HATEOAS-enabled response for system stats
/// ES: Respuesta habilitada con HATEOAS para estadísticas del sistema
/// </summary>
public record SystemStatsResponseWithLinks(
    SlotStatsResponse Slots,
    AuditStatsResponse Audit,
    Seq<Link> Links) : IHypermediaResource;
