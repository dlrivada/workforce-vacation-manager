using System;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using VacationApi.Domain.Logic;
using VacationApi.Domain.Models;
using LanguageExt;
using static LanguageExt.Prelude;

namespace Benchmarks;

/// <summary>
/// Benchmarks for pure functions in AllocationLogic
/// Measures performance and memory allocations
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class AllocationLogicBenchmarks
{
    private readonly DateOnly _startDay = new(2026, 1, 15);
    private readonly Option<Slot> _noSlot = Option<Slot>.None;
    private readonly Option<Slot> _existingSlot;
    private readonly Seq<DateOnly> _weekDays;

    public AllocationLogicBenchmarks()
    {
        _existingSlot = Some(new Slot(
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
        ));

        _weekDays = AllocationLogic.CalculateWeekDays(_startDay);
    }

    [Benchmark(Description = "Calculate 7 consecutive days from start date")]
    public Seq<DateOnly> CalculateWeekDays()
    {
        return AllocationLogic.CalculateWeekDays(_startDay);
    }

    [Benchmark(Description = "Format 7 DateOnly to ISO strings")]
    public Seq<string> FormatDays()
    {
        return AllocationLogic.FormatDays(_weekDays);
    }

    [Benchmark(Description = "Decide day allocation - no slot, available")]
    public AllocationDecision DecideDayAllocation_CanAllocate()
    {
        return AllocationLogic.DecideDayAllocation(_noSlot, slotsAvailable: true);
    }

    [Benchmark(Description = "Decide day allocation - no slot, full")]
    public AllocationDecision DecideDayAllocation_NoSlots()
    {
        return AllocationLogic.DecideDayAllocation(_noSlot, slotsAvailable: false);
    }

    [Benchmark(Description = "Decide day allocation - already allocated")]
    public AllocationDecision DecideDayAllocation_AlreadyAllocated()
    {
        return AllocationLogic.DecideDayAllocation(_existingSlot, slotsAvailable: true);
    }

    [Benchmark(Description = "Decide week allocation - 7/7 available")]
    public AllocationDecision DecideWeekAllocation_CanAllocate()
    {
        return AllocationLogic.DecideWeekAllocation(7, 7);
    }

    [Benchmark(Description = "Decide week allocation - 6/7 available")]
    public AllocationDecision DecideWeekAllocation_NotEnough()
    {
        return AllocationLogic.DecideWeekAllocation(6, 7);
    }

    [Benchmark(Description = "Check if all slots were held - exact match")]
    public bool AllSlotsWereHeld_Match()
    {
        return AllocationLogic.AllSlotsWereHeld(heldCount: 7, requiredCount: 7);
    }

    [Benchmark(Description = "Check if all slots were held - no match")]
    public bool AllSlotsWereHeld_NoMatch()
    {
        return AllocationLogic.AllSlotsWereHeld(heldCount: 6, requiredCount: 7);
    }

    [Benchmark(Description = "Check if all slots were allocated - exact match")]
    public bool AllSlotsWereAllocated_Match()
    {
        return AllocationLogic.AllSlotsWereAllocated(allocatedCount: 7, heldCount: 7);
    }

    [Benchmark(Description = "Check if all slots were allocated - no match")]
    public bool AllSlotsWereAllocated_NoMatch()
    {
        return AllocationLogic.AllSlotsWereAllocated(allocatedCount: 6, heldCount: 7);
    }

    [Benchmark(Description = "Full workflow: Calculate + Format week")]
    public Seq<string> FullWeekWorkflow()
    {
        var days = AllocationLogic.CalculateWeekDays(_startDay);
        return AllocationLogic.FormatDays(days);
    }
}
