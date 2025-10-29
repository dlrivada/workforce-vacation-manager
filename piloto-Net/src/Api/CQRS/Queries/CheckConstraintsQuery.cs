namespace VacationApi.CQRS.Queries;

/// <summary>
/// Query to check for constraint violations (more than 3 allocations per day)
/// </summary>
public record CheckConstraintsQuery(
    string? DeptIdHex = null
) : IQuery<ConstraintsResult>;

/// <summary>
/// Result containing constraint violations
/// </summary>
public record ConstraintsResult(
    int ViolationsFound,
    List<ConstraintViolation> Violations
);

/// <summary>
/// Information about a constraint violation
/// </summary>
public record ConstraintViolation(
    string Day,
    int Allocated,
    int Max,
    int Excess
);
