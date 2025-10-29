using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using VacationApi.Domain.Logic;
using VacationApi.Domain.Models;
using LanguageExt;
using static LanguageExt.Prelude;

namespace Tests.Domain;

/// <summary>
/// Unit tests for AllocationLogic - PURE functions (no I/O, no mocks needed)
/// These tests verify deterministic business logic without any database or external dependencies.
/// </summary>
public class AllocationLogicTests
{
    #region DecideDayAllocation Tests

    [Fact]
    public void DecideDayAllocation_WhenEmployeeAlreadyHasDay_ReturnsAlreadyAllocated()
    {
        // Arrange
        var existingSlot = new Slot(
            Id: 42,
            PeriodId: "period1",
            DeptId: "dept1",
            Day: new DateOnly(2026, 1, 15),
            SlotNo: 1,
            Status: SlotStatus.Allocated,
            EmployeeId: "emp1",
            HeldUntil: null,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow
        );
        var existingAllocation = Some(existingSlot);
        var slotsAvailable = true;

        // Act
        var decision = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);

        // Assert
        var allocatedDecision = Assert.IsType<AllocationDecision.AlreadyAllocated>(decision);
        Assert.Equal(42, allocatedDecision.ExistingSlotId);
    }

    [Fact]
    public void DecideDayAllocation_WhenNoExistingAndSlotsAvailable_ReturnsCanAllocate()
    {
        // Arrange
        var existingAllocation = Option<Slot>.None;
        var slotsAvailable = true;

        // Act
        var decision = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);

        // Assert
        Assert.IsType<AllocationDecision.CanAllocate>(decision);
    }

    [Fact]
    public void DecideDayAllocation_WhenNoExistingAndNoSlotsAvailable_ReturnsNoSlotsAvailable()
    {
        // Arrange
        var existingAllocation = Option<Slot>.None;
        var slotsAvailable = false;

        // Act
        var decision = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);

        // Assert
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision);
    }

    [Fact]
    public void DecideDayAllocation_IsDeterministic_AlwaysReturnsSameResult()
    {
        // Arrange
        var existingAllocation = Option<Slot>.None;
        var slotsAvailable = false;

        // Act
        var decision1 = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);
        var decision2 = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable);

        // Assert - Pure function always returns same output for same input
        Assert.Equal(decision1.GetType(), decision2.GetType());
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision1);
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision2);
    }

    #endregion

    #region DecideWeekAllocation Tests

    [Fact]
    public void DecideWeekAllocation_WhenAllDaysAvailable_ReturnsCanAllocate()
    {
        // Arrange
        var availableDaysCount = 7;
        var requiredDays = 7;

        // Act
        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays);

        // Assert
        Assert.IsType<AllocationDecision.CanAllocate>(decision);
    }

    [Fact]
    public void DecideWeekAllocation_WhenOnlyOneDay_ReturnsNoSlotsAvailable()
    {
        // Arrange
        var availableDaysCount = 1;
        var requiredDays = 7;

        // Act
        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays);

        // Assert
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision);
    }

    [Fact]
    public void DecideWeekAllocation_WhenZeroDays_ReturnsNoSlotsAvailable()
    {
        // Arrange
        var availableDaysCount = 0;
        var requiredDays = 7;

        // Act
        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays);

        // Assert
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision);
    }

    [Fact]
    public void DecideWeekAllocation_WhenExactlyEnoughDays_ReturnsCanAllocate()
    {
        // Arrange
        var availableDaysCount = 7;
        var requiredDays = 7;

        // Act
        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays);

        // Assert
        Assert.IsType<AllocationDecision.CanAllocate>(decision);
    }

    [Fact]
    public void DecideWeekAllocation_WhenSixDays_ReturnsNoSlotsAvailable()
    {
        // Arrange - Missing just one day
        var availableDaysCount = 6;
        var requiredDays = 7;

        // Act
        var decision = AllocationLogic.DecideWeekAllocation(availableDaysCount, requiredDays);

        // Assert
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision);
    }

    #endregion

    #region CalculateWeekDays Tests

    [Fact]
    public void CalculateWeekDays_Returns7ConsecutiveDays()
    {
        // Arrange
        var startDay = new DateOnly(2026, 1, 15); // Thursday

        // Act
        var weekDays = AllocationLogic.CalculateWeekDays(startDay);

        // Assert
        Assert.Equal(7, weekDays.Count);
        Assert.Equal(new DateOnly(2026, 1, 15), weekDays[0]); // Thu
        Assert.Equal(new DateOnly(2026, 1, 16), weekDays[1]); // Fri
        Assert.Equal(new DateOnly(2026, 1, 17), weekDays[2]); // Sat
        Assert.Equal(new DateOnly(2026, 1, 18), weekDays[3]); // Sun
        Assert.Equal(new DateOnly(2026, 1, 19), weekDays[4]); // Mon
        Assert.Equal(new DateOnly(2026, 1, 20), weekDays[5]); // Tue
        Assert.Equal(new DateOnly(2026, 1, 21), weekDays[6]); // Wed
    }

    [Fact]
    public void CalculateWeekDays_StartingMonday_Returns7Days()
    {
        // Arrange
        var startDay = new DateOnly(2026, 1, 5); // Monday

        // Act
        var weekDays = AllocationLogic.CalculateWeekDays(startDay);

        // Assert
        Assert.Equal(7, weekDays.Count);
        Assert.Equal(new DateOnly(2026, 1, 5), weekDays[0]);   // Mon
        Assert.Equal(new DateOnly(2026, 1, 11), weekDays[6]);  // Sun
    }

    [Fact]
    public void CalculateWeekDays_CrossesMonthBoundary_Returns7Days()
    {
        // Arrange
        var startDay = new DateOnly(2026, 1, 29); // Last days of January

        // Act
        var weekDays = AllocationLogic.CalculateWeekDays(startDay);

        // Assert
        Assert.Equal(7, weekDays.Count);
        Assert.Equal(new DateOnly(2026, 1, 29), weekDays[0]); // Jan 29
        Assert.Equal(new DateOnly(2026, 1, 30), weekDays[1]); // Jan 30
        Assert.Equal(new DateOnly(2026, 1, 31), weekDays[2]); // Jan 31
        Assert.Equal(new DateOnly(2026, 2, 1), weekDays[3]);  // Feb 1
        Assert.Equal(new DateOnly(2026, 2, 2), weekDays[4]);  // Feb 2
        Assert.Equal(new DateOnly(2026, 2, 3), weekDays[5]);  // Feb 3
        Assert.Equal(new DateOnly(2026, 2, 4), weekDays[6]);  // Feb 4
    }

    [Fact]
    public void CalculateWeekDays_IsDeterministic_AlwaysReturnsSameResult()
    {
        // Arrange
        var startDay = new DateOnly(2026, 6, 15);

        // Act
        var weekDays1 = AllocationLogic.CalculateWeekDays(startDay);
        var weekDays2 = AllocationLogic.CalculateWeekDays(startDay);

        // Assert - Pure function always returns same output for same input
        Assert.Equal(weekDays1.Count, weekDays2.Count);
        for (int i = 0; i < weekDays1.Count; i++)
        {
            Assert.Equal(weekDays1[i], weekDays2[i]);
        }
    }

    #endregion

    #region FormatDays Tests

    [Fact]
    public void FormatDays_Returns7DatesInIsoFormat()
    {
        // Arrange
        var days = new List<DateOnly>
        {
            new DateOnly(2026, 1, 15),
            new DateOnly(2026, 1, 16),
            new DateOnly(2026, 1, 17),
            new DateOnly(2026, 1, 18),
            new DateOnly(2026, 1, 19),
            new DateOnly(2026, 1, 20),
            new DateOnly(2026, 1, 21)
        }.ToSeq();

        // Act
        var formatted = AllocationLogic.FormatDays(days);

        // Assert
        Assert.Equal(7, formatted.Count);
        Assert.Equal("2026-01-15", formatted[0]);
        Assert.Equal("2026-01-16", formatted[1]);
        Assert.Equal("2026-01-17", formatted[2]);
        Assert.Equal("2026-01-18", formatted[3]);
        Assert.Equal("2026-01-19", formatted[4]);
        Assert.Equal("2026-01-20", formatted[5]);
        Assert.Equal("2026-01-21", formatted[6]);
    }

    [Fact]
    public void FormatDays_WithSingleDigitMonth_AddsPadding()
    {
        // Arrange
        var days = new List<DateOnly>
        {
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 2, 2),
            new DateOnly(2026, 3, 3)
        }.ToSeq();

        // Act
        var formatted = AllocationLogic.FormatDays(days);

        // Assert
        Assert.Equal("2026-01-01", formatted[0]);
        Assert.Equal("2026-02-02", formatted[1]);
        Assert.Equal("2026-03-03", formatted[2]);
    }

    [Fact]
    public void FormatDays_IsDeterministic_AlwaysReturnsSameResult()
    {
        // Arrange
        var days = new List<DateOnly>
        {
            new DateOnly(2026, 6, 15),
            new DateOnly(2026, 6, 16)
        }.ToSeq();

        // Act
        var formatted1 = AllocationLogic.FormatDays(days);
        var formatted2 = AllocationLogic.FormatDays(days);

        // Assert - Pure function always returns same output for same input
        Assert.Equal(formatted1.Count, formatted2.Count);
        for (int i = 0; i < formatted1.Count; i++)
        {
            Assert.Equal(formatted1[i], formatted2[i]);
        }
    }

    #endregion

    #region AllSlotsWereHeld Tests

    [Fact]
    public void AllSlotsWereHeld_WhenCountEqualsRequired_ReturnsTrue()
    {
        // Arrange
        var count = 7;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereHeld(count, required);

        // Assert
        Assert.True(result, "7 held slots meets requirement of 7");
    }

    [Fact]
    public void AllSlotsWereHeld_WhenCountLessThanRequired_ReturnsFalse()
    {
        // Arrange
        var count = 6;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereHeld(count, required);

        // Assert
        Assert.False(result, "6 held slots does not meet requirement of 7");
    }

    [Fact]
    public void AllSlotsWereHeld_WhenCountIsZero_ReturnsFalse()
    {
        // Arrange
        var count = 0;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereHeld(count, required);

        // Assert
        Assert.False(result, "0 held slots does not meet requirement of 7");
    }

    [Fact]
    public void AllSlotsWereHeld_WhenCountExceedsRequired_ReturnsFalse()
    {
        // Arrange - Overbooking scenario (should not happen, but logic requires exact match)
        var count = 8;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereHeld(count, required);

        // Assert
        Assert.False(result, "8 held slots does not exactly match requirement of 7");
    }

    #endregion

    #region AllSlotsWereAllocated Tests

    [Fact]
    public void AllSlotsWereAllocated_WhenCountEqualsRequired_ReturnsTrue()
    {
        // Arrange
        var count = 7;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereAllocated(count, required);

        // Assert
        Assert.True(result, "7 allocated slots meets requirement of 7");
    }

    [Fact]
    public void AllSlotsWereAllocated_WhenCountLessThanRequired_ReturnsFalse()
    {
        // Arrange
        var count = 5;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereAllocated(count, required);

        // Assert
        Assert.False(result, "5 allocated slots does not meet requirement of 7");
    }

    [Fact]
    public void AllSlotsWereAllocated_WhenCountIsZero_ReturnsFalse()
    {
        // Arrange
        var count = 0;
        var required = 7;

        // Act
        var result = AllocationLogic.AllSlotsWereAllocated(count, required);

        // Assert
        Assert.False(result, "0 allocated slots does not meet requirement of 7");
    }

    #endregion

    #region Integration Tests - Pure Functions Composition

    [Fact]
    public void CalculateAndFormatWeekDays_ReturnsCorrectSequence()
    {
        // Arrange
        var startDay = new DateOnly(2026, 1, 15);

        // Act - Composing two pure functions
        var weekDays = AllocationLogic.CalculateWeekDays(startDay);
        var formatted = AllocationLogic.FormatDays(weekDays);

        // Assert
        Assert.Equal(7, formatted.Count);
        Assert.Equal("2026-01-15", formatted[0]);
        Assert.Equal("2026-01-21", formatted[6]);
    }

    [Fact]
    public void DecisionMakingFlow_WhenEmployeeHasDay_ReturnsAlreadyAllocated()
    {
        // Arrange - Simulate the decision-making flow without DB
        var existingSlot = new Slot(
            Id: 100,
            PeriodId: "period1",
            DeptId: "dept1",
            Day: new DateOnly(2026, 1, 15),
            SlotNo: 1,
            Status: SlotStatus.Allocated,
            EmployeeId: "emp1",
            HeldUntil: null,
            CreatedAt: DateTime.UtcNow,
            UpdatedAt: DateTime.UtcNow
        );

        // Act - Pure decision making
        var decision = AllocationLogic.DecideDayAllocation(Some(existingSlot), slotsAvailable: true);

        // Assert
        var allocatedDecision = Assert.IsType<AllocationDecision.AlreadyAllocated>(decision);
        Assert.Equal(100, allocatedDecision.ExistingSlotId);
    }

    [Fact]
    public void DecisionMakingFlow_WhenNoSlotsAvailable_ReturnsNoSlots()
    {
        // Arrange
        var existingAllocation = Option<Slot>.None;

        // Act - Pure decision making
        var decision = AllocationLogic.DecideDayAllocation(existingAllocation, slotsAvailable: false);

        // Assert
        Assert.IsType<AllocationDecision.NoSlotsAvailable>(decision);
    }

    #endregion
}
