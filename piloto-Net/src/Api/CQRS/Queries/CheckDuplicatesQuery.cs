namespace VacationApi.CQRS.Queries;

/// <summary>
/// Query to check for duplicate allocations (same employee, multiple slots on same day)
/// </summary>
public record CheckDuplicatesQuery(
    string? DeptIdHex = null
) : IQuery<DuplicatesResult>;

/// <summary>
/// Result containing duplicate allocations information
/// </summary>
public record DuplicatesResult(
    int DuplicatesFound,
    List<DuplicateAllocation> Duplicates
);

/// <summary>
/// Information about a duplicate allocation
/// </summary>
public record DuplicateAllocation(
    string EmployeeId,
    string Day,
    int Count
);
