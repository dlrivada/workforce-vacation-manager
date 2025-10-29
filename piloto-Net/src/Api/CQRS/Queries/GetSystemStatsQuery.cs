namespace VacationApi.CQRS.Queries;

/// <summary>
/// Query to get system statistics
/// </summary>
public record GetSystemStatsQuery() : IQuery<SystemStatsResult>;

/// <summary>
/// Result containing system statistics
/// </summary>
public record SystemStatsResult(
    SlotStats Slots,
    AuditStats Audit
);

/// <summary>
/// Slot statistics
/// </summary>
public record SlotStats(
    int Total,
    int Allocated,
    int Available,
    double UtilizationPercent
);

/// <summary>
/// Audit statistics
/// </summary>
public record AuditStats(
    int TotalEvents
);
