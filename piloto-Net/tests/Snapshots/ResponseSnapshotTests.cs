using System;
using System.Threading.Tasks;
using Xunit;
using Moq;
using VerifyXunit;
using VacationApi.Services;
using VacationApi.Domain.Repositories;
using VacationApi.Models;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;

namespace Tests.Snapshots;

/// <summary>
/// Snapshot tests to detect unintended changes in response structures.
/// Uses Verify library to compare current responses against approved snapshots.
/// </summary>
public class ResponseSnapshotTests : VerifyBase
{
    private readonly Mock<IVacationRepository> _mockRepo;
    private readonly VacationService _service;

    public ResponseSnapshotTests() : base()
    {
        _mockRepo = new Mock<IVacationRepository>();
        _service = new VacationService(_mockRepo.Object);
    }

    [Fact]
    public async Task DayAllocation_SuccessResponse_MatchesSnapshot()
    {
        // Arrange
        var request = new DayRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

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

        // Act
        var result = await _service.AllocateDayAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task DayAllocation_ValidationError_MatchesSnapshot()
    {
        // Arrange
        var request = new DayRequest(
            PeriodIdHex: "INVALID",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        // Act
        var result = await _service.AllocateDayAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task DayAllocation_NoSlotsAvailable_MatchesSnapshot()
    {
        // Arrange
        var request = new DayRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        _mockRepo.Setup(r => r.FindExistingAllocationAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Option<VacationApi.Domain.Models.Slot>.None);

        _mockRepo.Setup(r => r.HasAvailableSlotsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(false);

        _mockRepo.Setup(r => r.CheckIdempotencyAsync(
                It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, Option<AllocationResult>>(Option<AllocationResult>.None));

        // Act
        var result = await _service.AllocateDayAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task DayAllocation_AlreadyAllocated_MatchesSnapshot()
    {
        // Arrange
        var request = new DayRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            Day: "2026-01-15"
        );

        var existingSlot = new VacationApi.Domain.Models.Slot(
            Id: 999,
            PeriodId: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptId: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            Day: new DateOnly(2026, 1, 15),
            SlotNo: 1,
            Status: VacationApi.Domain.Models.SlotStatus.Allocated,
            EmployeeId: "cccccccccccccccccccccccccccccccc",
            HeldUntil: null,
            CreatedAt: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        );

        _mockRepo.Setup(r => r.FindExistingAllocationAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Some(existingSlot));

        _mockRepo.Setup(r => r.CheckIdempotencyAsync(
                It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, Option<AllocationResult>>(Option<AllocationResult>.None));

        // Act
        var result = await _service.AllocateDayAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task WeekAllocation_SuccessResponse_MatchesSnapshot()
    {
        // Arrange
        var request = new WeekRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );

        _mockRepo.Setup(r => r.CountAvailableDaysAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Seq<string>>()))
            .ReturnsAsync(7);

        _mockRepo.Setup(r => r.HoldSlotsForWeekAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Seq<string>>(), It.IsAny<DateTime>()))
            .ReturnsAsync(Seq(101, 102, 103, 104, 105, 106, 107));

        _mockRepo.Setup(r => r.FinalizeWeekAllocationAsync(
                It.IsAny<Seq<int>>(), It.IsAny<string>()))
            .ReturnsAsync(7);

        _mockRepo.Setup(r => r.RecordWeekAllocationAuditAsync(
                It.IsAny<Seq<int>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _service.AllocateWeekAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task WeekAllocation_NotAllDaysAvailable_MatchesSnapshot()
    {
        // Arrange
        var request = new WeekRequest(
            PeriodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );

        _mockRepo.Setup(r => r.CountAvailableDaysAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Seq<string>>()))
            .ReturnsAsync(5);  // Only 5 out of 7 days available

        // Act
        var result = await _service.AllocateWeekAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }

    [Fact]
    public async Task WeekAllocation_ValidationError_MatchesSnapshot()
    {
        // Arrange
        var request = new WeekRequest(
            PeriodIdHex: "INVALID",
            DeptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            EmployeeIdHex: "cccccccccccccccccccccccccccccccc",
            StartDay: "2026-01-15"
        );

        // Act
        var result = await _service.AllocateWeekAsync(request);

        // Assert - Verify snapshot
        await Verify(result);
    }
}
