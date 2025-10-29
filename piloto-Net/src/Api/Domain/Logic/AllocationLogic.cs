using LanguageExt;
using VacationApi.Domain.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Domain.Logic;

/// <summary>
/// Business logic for vacation allocation decisions.
/// These functions make decisions without executing them - no database access or I/O.
/// </summary>
public static class AllocationLogic
{
    /// <summary>
    /// Decides if a day can be allocated based on existing allocation and slot availability.
    /// Returns AlreadyAllocated if employee already has this day (idempotent behavior).
    /// </summary>
    /// <param name="existingAllocation">Existing slot if employee already has this day allocated.</param>
    /// <param name="slotsAvailable">Whether there are any available slots for this day.</param>
    /// <returns>
    /// AlreadyAllocated if employee has the day, CanAllocate if slots available,
    /// or NoSlotsAvailable if no slots available.
    /// </returns>
    public static AllocationDecision DecideDayAllocation(
        Option<Slot> existingAllocation,
        bool slotsAvailable) =>
        existingAllocation.Match<AllocationDecision>(
            Some: slot => new AllocationDecision.AlreadyAllocated(slot.Id),
            None: () => slotsAvailable
                ? new AllocationDecision.CanAllocate()
                : new AllocationDecision.NoSlotsAvailable());

    /// <summary>
    /// Decides if a week can be allocated based on available day count.
    /// Week allocation requires all 7 days to be available.
    /// </summary>
    /// <param name="availableDaysCount">Number of days with available slots.</param>
    /// <param name="requiredDays">Number of consecutive days required (default 7).</param>
    /// <returns>CanAllocate if enough days available, NoSlotsAvailable otherwise.</returns>
    public static AllocationDecision DecideWeekAllocation(
        int availableDaysCount,
        int requiredDays = 7)
    {
        return availableDaysCount >= requiredDays
            ? new AllocationDecision.CanAllocate()
            : new AllocationDecision.NoSlotsAvailable();
    }

    /// <summary>
    /// Calculates 7 consecutive dates starting from the given day.
    /// </summary>
    /// <param name="startDay">The first day of the week.</param>
    /// <returns>Sequence of 7 consecutive DateOnly values.</returns>
    public static Seq<DateOnly> CalculateWeekDays(DateOnly startDay) =>
        Seq(
            startDay,
            startDay.AddDays(1),
            startDay.AddDays(2),
            startDay.AddDays(3),
            startDay.AddDays(4),
            startDay.AddDays(5),
            startDay.AddDays(6)
        );

    /// <summary>
    /// Formats a sequence of dates to YYYY-MM-DD strings.
    /// </summary>
    /// <param name="days">Sequence of DateOnly values.</param>
    /// <returns>Sequence of date strings in YYYY-MM-DD format.</returns>
    public static Seq<string> FormatDays(Seq<DateOnly> days) =>
        days.Map(d => d.ToString("yyyy-MM-dd"));

    /// <summary>
    /// Verifies that all required slots were successfully held in Phase 1 of two-phase commit.
    /// </summary>
    /// <param name="heldCount">Number of slots actually held.</param>
    /// <param name="requiredCount">Number of slots that should have been held.</param>
    /// <returns>True if all slots were held, false if any failed.</returns>
    public static bool AllSlotsWereHeld(int heldCount, int requiredCount) =>
        heldCount == requiredCount;

    /// <summary>
    /// Verifies that all held slots were successfully allocated in Phase 2 of two-phase commit.
    /// </summary>
    /// <param name="allocatedCount">Number of slots successfully allocated.</param>
    /// <param name="heldCount">Number of slots that were held.</param>
    /// <returns>True if all held slots were allocated, false if any failed.</returns>
    public static bool AllSlotsWereAllocated(int allocatedCount, int heldCount) =>
        allocatedCount == heldCount;
}
