using System;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using VacationApi.Services;
using VacationApi.Domain.Repositories;
using VacationApi.Models;
using Moq;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;

namespace Benchmarks;

/// <summary>
/// Integration benchmarks for end-to-end performance testing
/// Measures full request pipeline including orchestration layer
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class IntegrationBenchmarks
{
    private IVacationService _service = null!;
    private Mock<IVacationRepository> _mockRepo = null!;
    private DayRequest _validDayRequest = null!;
    private WeekRequest _validWeekRequest = null!;
    private DayRequest _invalidDayRequest = null!;

    [GlobalSetup]
    public void Setup()
    {
        _mockRepo = new Mock<IVacationRepository>();

        // Setup mock repository responses for day allocation
        _mockRepo.Setup(r => r.FindExistingAllocationAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Option<VacationApi.Domain.Models.Slot>.None);

        _mockRepo.Setup(r => r.HasAvailableSlotsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);

        _mockRepo.Setup(r => r.TryAllocateSlotAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, int>(12345));

        _mockRepo.Setup(r => r.CheckIdempotencyAsync(
                It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, Option<AllocationResult>>(Option<AllocationResult>.None));

        _mockRepo.Setup(r => r.SaveIdempotencyResultAsync(
                It.IsAny<string>(), It.IsAny<AllocationResult>()))
            .Returns(Task.CompletedTask);

        _mockRepo.Setup(r => r.RecordAllocationAuditAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Week request setup
        var weekDays = Seq("2026-01-15", "2026-01-16", "2026-01-17", "2026-01-18", "2026-01-19", "2026-01-20", "2026-01-21");

        _mockRepo.Setup(r => r.CountAvailableDaysAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Seq<string>>()))
            .ReturnsAsync(7);

        _mockRepo.Setup(r => r.HoldSlotsForWeekAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Seq<string>>(), It.IsAny<DateTime>()))
            .ReturnsAsync(Seq(1, 2, 3, 4, 5, 6, 7));

        _mockRepo.Setup(r => r.FinalizeWeekAllocationAsync(
                It.IsAny<Seq<int>>(), It.IsAny<string>()))
            .ReturnsAsync(7);

        _mockRepo.Setup(r => r.RecordWeekAllocationAuditAsync(
                It.IsAny<Seq<int>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        _mockRepo.Setup(r => r.CleanupExpiredSlotsAsync())
            .ReturnsAsync(0);

        // Create service (no decorators for pure performance measurement)
        _service = new VacationService(_mockRepo.Object);

        // Setup test requests
        _validDayRequest = new DayRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        _validWeekRequest = new WeekRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );

        _invalidDayRequest = new DayRequest("INVALID", "dept", "emp", "2026-01-15");
    }

    #region Day Allocation Benchmarks

    [Benchmark(Description = "Full day allocation pipeline - happy path")]
    public async Task<bool> DayAllocation_HappyPath()
    {
        var result = await _service.AllocateDayAsync(_validDayRequest);
        return result.IsRight;
    }

    [Benchmark(Description = "Day allocation with idempotency key")]
    public async Task<bool> DayAllocation_WithIdempotencyKey()
    {
        var result = await _service.AllocateDayAsync(
            _validDayRequest,
            idempotencyKey: "test-key-123");
        return result.IsRight;
    }

    [Benchmark(Description = "Day allocation with full tracing context")]
    public async Task<bool> DayAllocation_WithTracing()
    {
        var result = await _service.AllocateDayAsync(
            _validDayRequest,
            idempotencyKey: "test-key-123",
            traceId: "trace-abc",
            requestId: "req-xyz"
        );
        return result.IsRight;
    }

    #endregion

    #region Week Allocation Benchmarks

    [Benchmark(Description = "Full week allocation pipeline - happy path")]
    public async Task<bool> WeekAllocation_HappyPath()
    {
        var result = await _service.AllocateWeekAsync(_validWeekRequest);
        return result.IsRight;
    }

    [Benchmark(Description = "Week allocation with full tracing context")]
    public async Task<bool> WeekAllocation_WithTracing()
    {
        var result = await _service.AllocateWeekAsync(
            _validWeekRequest,
            traceId: "trace-def",
            requestId: "req-uvw"
        );
        return result.IsRight;
    }

    #endregion

    #region Cleanup Benchmarks

    [Benchmark(Description = "Cleanup expired holds")]
    public async Task<int> CleanupExpired()
    {
        return await _service.CleanupExpiredAsync();
    }

    #endregion

    #region Validation Benchmarks (Invalid Inputs)

    [Benchmark(Description = "Day allocation with invalid request - validation fail")]
    public async Task<bool> DayAllocation_InvalidRequest()
    {
        var result = await _service.AllocateDayAsync(_invalidDayRequest);
        return result.IsLeft;
    }

    [Benchmark(Description = "Week allocation with invalid request - validation fail")]
    public async Task<bool> WeekAllocation_InvalidRequest()
    {
        var invalidRequest = new WeekRequest("INVALID", "dept", "emp", "2026-01-15");
        var result = await _service.AllocateWeekAsync(invalidRequest);
        return result.IsLeft;
    }

    #endregion

    #region Comparison: Validation vs Full Pipeline

    [Benchmark(Baseline = true, Description = "BASELINE: Pure validation only (no I/O)")]
    public bool PureValidation_DayRequest()
    {
        var result = VacationApi.Domain.Validation.RequestValidation.ValidateDayRequest(_validDayRequest);
        return result.IsRight;
    }

    [Benchmark(Description = "Full pipeline overhead vs pure validation")]
    public async Task<bool> FullPipeline_DayRequest()
    {
        var result = await _service.AllocateDayAsync(_validDayRequest);
        return result.IsRight;
    }

    #endregion
}
