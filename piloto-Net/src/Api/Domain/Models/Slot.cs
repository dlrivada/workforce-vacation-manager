namespace VacationApi.Domain.Models;

/// <summary>
/// EN: Pure domain model representing a vacation slot
/// EN: Immutable record with no behavior (just data)
/// ES: Modelo de dominio puro representando un slot de vacaciones
/// ES: Record inmutable sin comportamiento (solo datos)
/// </summary>
public sealed record Slot(
    int Id,
    string PeriodId,
    string DeptId,
    DateOnly Day,
    int SlotNo,
    SlotStatus Status,
    string? EmployeeId,
    DateTime? HeldUntil,
    DateTime CreatedAt,
    DateTime UpdatedAt
);

/// <summary>
/// EN: Slot status enumeration
/// ES: Enumeración de estados de slot
/// </summary>
public enum SlotStatus
{
    Available,
    Held,
    Allocated
}
