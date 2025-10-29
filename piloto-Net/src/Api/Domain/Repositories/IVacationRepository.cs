using LanguageExt;
using LanguageExt.Common;
using VacationApi.Domain.Models;
using VacationApi.Models;

namespace VacationApi.Domain.Repositories;

/// <summary>
/// Repository interface for vacation allocation data access.
/// This is the boundary between business logic and database operations.
/// </summary>
public interface IVacationRepository
{
    // Query Operations

    /// <summary>
    /// Finds an existing allocation for a specific employee on a specific day.
    /// </summary>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="employeeId">Employee identifier.</param>
    /// <param name="day">Date in YYYY-MM-DD format.</param>
    /// <returns>Some(Slot) if employee has this day allocated, None otherwise.</returns>
    Task<Option<Slot>> FindExistingAllocationAsync(
        string periodId,
        string deptId,
        string employeeId,
        string day);

    /// <summary>
    /// Checks if there are any available slots for a specific day.
    /// </summary>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="day">Date in YYYY-MM-DD format.</param>
    /// <returns>True if at least one slot is available, false otherwise.</returns>
    Task<bool> HasAvailableSlotsAsync(
        string periodId,
        string deptId,
        string day);

    /// <summary>
    /// Counts how many distinct days have at least one available slot.
    /// Used for week allocation to verify all 7 days are available.
    /// </summary>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="days">Sequence of dates in YYYY-MM-DD format.</param>
    /// <returns>Number of days that have available slots.</returns>
    Task<int> CountAvailableDaysAsync(
        string periodId,
        string deptId,
        Seq<string> days);

    // Command Operations

    /// <summary>
    /// Allocates a slot with pessimistic locking (FOR UPDATE SKIP LOCKED).
    /// Returns slot ID or error if none available.
    /// </summary>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="employeeId">Employee identifier.</param>
    /// <param name="day">Date in YYYY-MM-DD format.</param>
    /// <returns>Right(slotId) if allocated, Left(error) if no slots available.</returns>
    Task<Either<Error, int>> TryAllocateSlotAsync(
        string periodId,
        string deptId,
        string employeeId,
        string day);

    /// <summary>
    /// Holds multiple slots for two-phase commit in week allocations.
    /// Slots remain HELD until finalized or expired.
    /// </summary>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="days">Sequence of dates in YYYY-MM-DD format.</param>
    /// <param name="heldUntil">Expiration time for held slots.</param>
    /// <returns>Sequence of held slot IDs (empty if any day failed to hold).</returns>
    Task<Seq<int>> HoldSlotsForWeekAsync(
        string periodId,
        string deptId,
        Seq<string> days,
        DateTime heldUntil);

    /// <summary>
    /// Transitions held slots to ALLOCATED state.
    /// Returns count of successfully allocated slots.
    /// </summary>
    /// <param name="slotIds">IDs of slots to finalize.</param>
    /// <param name="employeeId">Employee identifier to assign slots to.</param>
    /// <returns>Number of slots successfully transitioned to ALLOCATED.</returns>
    Task<int> FinalizeWeekAllocationAsync(
        Seq<int> slotIds,
        string employeeId);

    /// <summary>
    /// Rolls back held slots to AVAILABLE state.
    /// Used when week allocation fails after partial hold.
    /// </summary>
    /// <param name="slotIds">IDs of slots to release.</param>
    Task RollbackHeldSlotsAsync(Seq<int> slotIds);

    /// <summary>
    /// Releases all slots that were held but expired (held_until past current time).
    /// </summary>
    /// <returns>Number of slots cleaned up.</returns>
    Task<int> CleanupExpiredSlotsAsync();

    // Idempotency Operations

    /// <summary>
    /// Checks if operation was already executed using idempotency key.
    /// Creates key entry if not found (to prevent race conditions).
    /// </summary>
    /// <param name="idempotencyKey">Unique key for this operation.</param>
    /// <param name="scope">Operation scope (e.g., "alloc-day").</param>
    /// <returns>
    /// Right(Some(result)) if operation was already executed,
    /// Right(None) if this is the first attempt,
    /// Left(error) if operation failed.
    /// </returns>
    Task<Either<Error, Option<AllocationResult>>> CheckIdempotencyAsync(
        string idempotencyKey,
        string scope);

    /// <summary>
    /// Saves the result of an operation for future idempotency checks.
    /// </summary>
    /// <param name="idempotencyKey">Unique key for this operation.</param>
    /// <param name="result">Result to cache.</param>
    Task SaveIdempotencyResultAsync(
        string idempotencyKey,
        AllocationResult result);

    // Audit Operations

    /// <summary>
    /// Records a single day allocation in the audit log.
    /// </summary>
    /// <param name="slotId">ID of allocated slot.</param>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="employeeId">Employee identifier.</param>
    /// <param name="day">Date in YYYY-MM-DD format.</param>
    /// <param name="traceId">Distributed tracing correlation ID.</param>
    /// <param name="requestId">Request correlation ID.</param>
    Task RecordAllocationAuditAsync(
        int slotId,
        string periodId,
        string deptId,
        string employeeId,
        string day,
        string? traceId,
        string? requestId);

    /// <summary>
    /// Records a week allocation in the audit log.
    /// </summary>
    /// <param name="slotIds">IDs of all allocated slots.</param>
    /// <param name="periodId">Period identifier.</param>
    /// <param name="deptId">Department identifier.</param>
    /// <param name="employeeId">Employee identifier.</param>
    /// <param name="startDay">First day of the week in YYYY-MM-DD format.</param>
    /// <param name="traceId">Distributed tracing correlation ID.</param>
    /// <param name="requestId">Request correlation ID.</param>
    Task RecordWeekAllocationAuditAsync(
        Seq<int> slotIds,
        string periodId,
        string deptId,
        string employeeId,
        string startDay,
        string? traceId,
        string? requestId);
}
