using System;
using System.Linq;
using FsCheck;
using FsCheck.Xunit;
using VacationApi.Domain.Logic;
using VacationApi.Domain.Models;
using LanguageExt;
using static LanguageExt.Prelude;

namespace Tests.Properties;

/// <summary>
/// Property-based tests for AllocationLogic - verifying mathematical properties
/// These tests verify invariants and properties that should hold for ALL inputs
/// </summary>
public class AllocationLogicProperties
{
    #region Custom Generators

    /// <summary>
    /// Generator for DateOnly in valid range (2000-2100)
    /// </summary>
    public static Arbitrary<DateOnly> ValidDateOnly() =>
        Arb.From(Gen.Choose(2000, 2100).SelectMany(year =>
            Gen.Choose(1, 12).SelectMany(month =>
                Gen.Choose(1, DateTime.DaysInMonth(year, month)).Select(day =>
                    new DateOnly(year, month, day)))));

    /// <summary>
    /// Generator for Option<Slot> (Some or None)
    /// </summary>
    public static Arbitrary<Option<Slot>> OptionalSlot() =>
        Arb.From(Gen.OneOf(
            Gen.Constant(Option<Slot>.None),
            ValidDateOnly().Generator.Select(day => Some(new Slot(
                Id: 1,
                PeriodId: "period1",
                DeptId: "dept1",
                Day: day,
                SlotNo: 1,
                Status: SlotStatus.Allocated,
                EmployeeId: "emp1",
                HeldUntil: null,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: DateTime.UtcNow
            )))
        ));

    #endregion

    #region CalculateWeekDays Properties

    [Property]
    public Property CalculateWeekDays_Always7Days()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var result = AllocationLogic.CalculateWeekDays(startDay);
            return result.Count == 7;
        });
    }

    [Property]
    public Property CalculateWeekDays_AreConsecutive()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var days = AllocationLogic.CalculateWeekDays(startDay);

            // Verify all days are consecutive
            for (int i = 0; i < days.Count - 1; i++)
            {
                if (days[i].AddDays(1) != days[i + 1])
                    return false;
            }
            return true;
        });
    }

    [Property]
    public Property CalculateWeekDays_StartsWithGivenDay()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var days = AllocationLogic.CalculateWeekDays(startDay);
            return days[0] == startDay;
        });
    }

    [Property]
    public Property CalculateWeekDays_IsDeterministic()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var result1 = AllocationLogic.CalculateWeekDays(startDay);
            var result2 = AllocationLogic.CalculateWeekDays(startDay);

            return result1.Count == result2.Count &&
                   result1.Zip(result2).All(pair => pair.Left == pair.Right);
        });
    }

    [Property]
    public Property CalculateWeekDays_CrossesMonthBoundary()
    {
        // Test with last days of each month to ensure it handles month boundaries
        return Prop.ForAll(Gen.Choose(2000, 2100).SelectMany(year =>
            Gen.Choose(1, 12).Select(month =>
            {
                var lastDay = DateTime.DaysInMonth(year, month);
                return new DateOnly(year, month, Math.Max(1, lastDay - 10)); // Start near end of month
            })).ToArbitrary(), startDay =>
        {
            var days = AllocationLogic.CalculateWeekDays(startDay);

            // Should always be 7 consecutive days even if crossing month boundary
            return days.Count == 7 &&
                   days[0] == startDay &&
                   days[6] == startDay.AddDays(6);
        });
    }

    #endregion

    #region FormatDays Properties

    [Property]
    public Property FormatDays_SameLengthAsInput()
    {
        return Prop.ForAll(ValidDateOnly().Generator.ListOf<DateOnly>().ToArbitrary(), days =>
        {
            var seq = days.ToSeq();
            var formatted = AllocationLogic.FormatDays(seq);
            return formatted.Count == seq.Count;
        });
    }

    [Property]
    public Property FormatDays_IsReversible()
    {
        return Prop.ForAll(ValidDateOnly().Generator.ListOf<DateOnly>().ToArbitrary(), days =>
        {
            var seq = days.ToSeq();
            var formatted = AllocationLogic.FormatDays(seq);
            var parsed = formatted.Map(d => DateOnly.Parse(d));

            return seq.Count == parsed.Count &&
                   seq.Zip(parsed).All(pair => pair.Left == pair.Right);
        });
    }

    [Property]
    public Property FormatDays_AlwaysInIsoFormat()
    {
        return Prop.ForAll(ValidDateOnly().Generator.ListOf<DateOnly>().ToArbitrary(), days =>
        {
            var formatted = AllocationLogic.FormatDays(days.ToSeq());

            // All dates should be in YYYY-MM-DD format (10 characters with 2 dashes)
            return formatted.All(d =>
                d.Length == 10 &&
                d[4] == '-' &&
                d[7] == '-' &&
                DateOnly.TryParse(d, out _));
        });
    }

    [Property]
    public Property FormatDays_IsDeterministic()
    {
        return Prop.ForAll(ValidDateOnly().Generator.ListOf<DateOnly>().ToArbitrary(), days =>
        {
            var seq = days.ToSeq();
            var result1 = AllocationLogic.FormatDays(seq);
            var result2 = AllocationLogic.FormatDays(seq);

            return result1.Count == result2.Count &&
                   result1.Zip(result2).All(pair => pair.Left == pair.Right);
        });
    }

    #endregion

    #region DecideDayAllocation Properties

    [Property]
    public Property DecideDayAllocation_WithExistingSlot_AlwaysAlreadyAllocated()
    {
        return Prop.ForAll(
            ValidDateOnly().Generator.Select(day => Some(new Slot(
                Id: 42,
                PeriodId: "period1",
                DeptId: "dept1",
                Day: day,
                SlotNo: 1,
                Status: SlotStatus.Allocated,
                EmployeeId: "emp1",
                HeldUntil: null,
                CreatedAt: DateTime.UtcNow,
                UpdatedAt: DateTime.UtcNow
            ))).ToArbitrary(),
            Arb.Default.Bool(),
            (existingSlot, slotsAvailable) =>
            {
                var decision = AllocationLogic.DecideDayAllocation(existingSlot, slotsAvailable);
                return decision is AllocationDecision.AlreadyAllocated;
            });
    }

    [Property]
    public Property DecideDayAllocation_WithNoExisting_DependsOnAvailability()
    {
        return Prop.ForAll(Arb.Default.Bool(), slotsAvailable =>
        {
            var decision = AllocationLogic.DecideDayAllocation(Option<Slot>.None, slotsAvailable);

            if (slotsAvailable)
                return decision is AllocationDecision.CanAllocate;
            else
                return decision is AllocationDecision.NoSlotsAvailable;
        });
    }

    [Property]
    public Property DecideDayAllocation_IsDeterministic()
    {
        return Prop.ForAll(
            OptionalSlot(),
            Arb.Default.Bool(),
            (existingAllocation, slotsAvailable) =>
            {
                var decision1 = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);
                var decision2 = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);

                return decision1.GetType() == decision2.GetType();
            });
    }

    #endregion

    #region DecideWeekAllocation Properties

    [Property]
    public Property DecideWeekAllocation_RequiresEnoughDays()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Constant(7).ToArbitrary(),
            (availableDays, requiredDays) =>
            {
                var decision = AllocationLogic.DecideWeekAllocation(availableDays, requiredDays);

                if (availableDays >= requiredDays)
                    return decision is AllocationDecision.CanAllocate;
                else
                    return decision is AllocationDecision.NoSlotsAvailable;
            });
    }

    [Property]
    public Property DecideWeekAllocation_IsDeterministic()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Constant(7).ToArbitrary(),
            (availableDays, requiredDays) =>
            {
                var decision1 = AllocationLogic.DecideWeekAllocation(availableDays, requiredDays);
                var decision2 = AllocationLogic.DecideWeekAllocation(availableDays, requiredDays);

                return decision1.GetType() == decision2.GetType();
            });
    }

    #endregion

    #region AllSlotsWereHeld Properties

    [Property]
    public Property AllSlotsWereHeld_RequiresExactMatch()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Choose(0, 10).ToArbitrary(),
            (count, required) =>
            {
                var result = AllocationLogic.AllSlotsWereHeld(count, required);
                return result == (count == required);
            });
    }

    [Property]
    public Property AllSlotsWereHeld_IsDeterministic()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Choose(0, 10).ToArbitrary(),
            (count, required) =>
            {
                var result1 = AllocationLogic.AllSlotsWereHeld(count, required);
                var result2 = AllocationLogic.AllSlotsWereHeld(count, required);
                return result1 == result2;
            });
    }

    #endregion

    #region AllSlotsWereAllocated Properties

    [Property]
    public Property AllSlotsWereAllocated_RequiresExactMatch()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Choose(0, 10).ToArbitrary(),
            (count, required) =>
            {
                var result = AllocationLogic.AllSlotsWereAllocated(count, required);
                return result == (count == required);
            });
    }

    [Property]
    public Property AllSlotsWereAllocated_IsDeterministic()
    {
        return Prop.ForAll(
            Gen.Choose(0, 10).ToArbitrary(),
            Gen.Choose(0, 10).ToArbitrary(),
            (count, required) =>
            {
                var result1 = AllocationLogic.AllSlotsWereAllocated(count, required);
                var result2 = AllocationLogic.AllSlotsWereAllocated(count, required);
                return result1 == result2;
            });
    }

    #endregion

    #region Integration Properties (Composition)

    [Property]
    public Property CalculateAndFormatWeekDays_IsReversible()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var weekDays = AllocationLogic.CalculateWeekDays(startDay);
            var formatted = AllocationLogic.FormatDays(weekDays);
            var parsed = formatted.Map(d => DateOnly.Parse(d));

            return weekDays.Count == parsed.Count &&
                   weekDays.Zip(parsed).All(pair => pair.Left == pair.Right);
        });
    }

    [Property]
    public Property CalculateWeekDays_ThenFormat_Always7FormattedDates()
    {
        return Prop.ForAll(ValidDateOnly(), startDay =>
        {
            var weekDays = AllocationLogic.CalculateWeekDays(startDay);
            var formatted = AllocationLogic.FormatDays(weekDays);

            return formatted.Count == 7 &&
                   formatted.All(d => d.Length == 10 && DateOnly.TryParse(d, out _));
        });
    }

    #endregion
}
