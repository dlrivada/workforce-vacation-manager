namespace VacationApi.CQRS.Queries;

/// <summary>
/// Query to get all allocations for a specific day and department
/// </summary>
public record GetDayAllocationsQuery(
    string Day,
    string DeptIdHex
) : IQuery<DayAllocationsResult>;

/// <summary>
/// Result containing day allocations information
/// </summary>
public record DayAllocationsResult(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<SlotAllocation> Slots
);

/// <summary>
/// Single slot allocation information
/// </summary>
public record SlotAllocation(
    int SlotNo,
    string? EmployeeId,
    string Status
);
