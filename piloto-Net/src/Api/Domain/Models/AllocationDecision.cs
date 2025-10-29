namespace VacationApi.Domain.Models;

/// <summary>
/// Represents the result of allocation decision logic.
/// This is a decision model, not an execution result.
/// </summary>
public abstract record AllocationDecision
{
    public sealed record AlreadyAllocated(int ExistingSlotId) : AllocationDecision;
    public sealed record CanAllocate : AllocationDecision;
    public sealed record NoSlotsAvailable : AllocationDecision;
}
