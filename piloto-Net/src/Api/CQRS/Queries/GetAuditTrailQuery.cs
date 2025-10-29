using System.Text.Json;

namespace VacationApi.CQRS.Queries;

/// <summary>
/// Query to get audit trail events with optional filtering
/// </summary>
public record GetAuditTrailQuery(
    string? CorrelationId = null,
    string? Day = null,
    int Limit = 50
) : IQuery<AuditTrailResult>;

/// <summary>
/// Result containing audit events
/// </summary>
public record AuditTrailResult(
    int Count,
    List<AuditEvent> Events
);

/// <summary>
/// Single audit event information
/// </summary>
public record AuditEvent(
    string TraceId,
    string RequestId,
    string EventType,
    JsonElement Data,
    DateTime CreatedAt
);
