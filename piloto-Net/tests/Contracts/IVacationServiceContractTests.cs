using System;
using System.Threading.Tasks;
using Xunit;
using VacationApi.Services;
using VacationApi.Models;
using VacationApi.Domain.Models;
using VacationApi.Domain.Repositories;
using VacationApi.Data;
using VacationApi.Services.Decorators;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;
using Moq;
using Microsoft.Extensions.Logging;

namespace Tests.Contracts;

/// <summary>
/// Contract tests for IVacationService - verifies that ALL implementations respect the contract
/// These tests ensure Liskov Substitution Principle is not violated
/// </summary>
public class IVacationServiceContractTests
{
    #region Contract: AllocateDayAsync

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithInvalidPeriodId_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new DayRequest("INVALID", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await service.AllocateDayAsync(invalidRequest);

        // Assert - ALL implementations must reject invalid IDs
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid period ID");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithInvalidDeptId_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "SHORT", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await service.AllocateDayAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid dept ID");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithInvalidEmployeeId_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "TOO_LONG_" + new string('x', 100), "2026-01-15");

        // Act
        var result = await service.AllocateDayAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid employee ID");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithInvalidDate_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "not-a-date");

        // Act
        var result = await service.AllocateDayAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid date format");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithDateOutOfRange_ReturnsError(IVacationService service)
    {
        // Arrange - Date in year 1999 (before 2000)
        var invalidRequest = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "1999-12-31");

        // Act
        var result = await service.AllocateDayAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject date out of range");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_IsDeterministic(IVacationService service)
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act - Call twice with no idempotency key (different results expected but deterministic error types)
        var result1 = await service.AllocateDayAsync(request);
        var result2 = await service.AllocateDayAsync(request);

        // Assert - Same type of result (both success or both error)
        Assert.Equal(result1.IsLeft, result2.IsLeft);
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateDayAsync_WithIdempotencyKey_ReturnsConsistentResult(IVacationService service)
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-06-15");
        var idempotencyKey = $"test-{Guid.NewGuid()}";

        // Act - Call twice with same idempotency key
        var result1 = await service.AllocateDayAsync(request, idempotencyKey);
        var result2 = await service.AllocateDayAsync(request, idempotencyKey);

        // Assert - Should return same result (idempotency guarantee)
        var slotId1 = result1.Match(Right: r => r.SlotId, Left: _ => (int?)null);
        var slotId2 = result2.Match(Right: r => r.SlotId, Left: _ => (int?)null);

        Assert.Equal(slotId1, slotId2);
        Assert.Equal(result1.IsLeft, result2.IsLeft);
    }

    #endregion

    #region Contract: AllocateWeekAsync

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateWeekAsync_WithInvalidIds_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new WeekRequest("INVALID", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await service.AllocateWeekAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid IDs in week request");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateWeekAsync_WithInvalidStartDay_ReturnsError(IVacationService service)
    {
        // Arrange
        var invalidRequest = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "invalid-date");

        // Act
        var result = await service.AllocateWeekAsync(invalidRequest);

        // Assert
        Assert.True(result.IsLeft, $"Implementation {service.GetType().Name} should reject invalid start day");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_AllocateWeekAsync_IsDeterministic(IVacationService service)
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-02-01");

        // Act
        var result1 = await service.AllocateWeekAsync(request);
        var result2 = await service.AllocateWeekAsync(request);

        // Assert - Same type of result
        Assert.Equal(result1.IsLeft, result2.IsLeft);
    }

    #endregion

    #region Contract: CleanupExpiredAsync

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_CleanupExpiredAsync_AlwaysSucceeds(IVacationService service)
    {
        // Act
        var count = await service.CleanupExpiredAsync();

        // Assert - Cleanup should always succeed (returns count >= 0)
        Assert.True(count >= 0, $"Implementation {service.GetType().Name} should return non-negative count");
    }

    [Theory]
    [MemberData(nameof(GetAllImplementations))]
    public async Task Contract_CleanupExpiredAsync_IsDeterministic(IVacationService service)
    {
        // Act - Call twice in succession
        var count1 = await service.CleanupExpiredAsync();
        var count2 = await service.CleanupExpiredAsync();

        // Assert - Both should succeed with non-negative counts
        Assert.True(count1 >= 0);
        Assert.True(count2 >= 0);

        // Second call should return 0 or same (no more expired slots)
        Assert.True(count2 <= count1, "Second cleanup should find same or fewer expired slots");
    }

    #endregion

    #region Test Data: All Implementations

    /// <summary>
    /// Returns all implementations of IVacationService for contract testing
    /// This ensures all decorators and the core service respect the same contract
    /// </summary>
    public static TheoryData<IVacationService> GetAllImplementations()
    {
        var data = new TheoryData<IVacationService>();

        // Create a mock repository that will be used by all implementations
        var mockRepo = new Mock<IVacationRepository>();

        // Setup mock to return valid responses for valid inputs (tests will use invalid inputs)
        mockRepo.Setup(r => r.FindExistingAllocationAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Option<Slot>.None);

        mockRepo.Setup(r => r.HasAvailableSlotsAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);

        mockRepo.Setup(r => r.TryAllocateSlotAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, int>(1));

        mockRepo.Setup(r => r.CheckIdempotencyAsync(
                It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, Option<AllocationResult>>(Option<AllocationResult>.None));

        mockRepo.Setup(r => r.CleanupExpiredSlotsAsync())
            .ReturnsAsync(0);

        mockRepo.Setup(r => r.SaveIdempotencyResultAsync(
                It.IsAny<string>(), It.IsAny<AllocationResult>()))
            .Returns(Task.CompletedTask);

        mockRepo.Setup(r => r.RecordAllocationAuditAsync(
                It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Core service
        var coreService = new VacationService(mockRepo.Object);
        data.Add(coreService);

        // Validation decorator wrapping core service
        var mockValidationLogger = new Mock<ILogger<ValidationVacationServiceDecorator>>();
        var validationDecorator = new ValidationVacationServiceDecorator(coreService, mockValidationLogger.Object);
        data.Add(validationDecorator);

        // Error handling decorator wrapping core service
        var mockErrorLogger = new Mock<ILogger<ErrorHandlingVacationServiceDecorator>>();
        var errorHandlingDecorator = new ErrorHandlingVacationServiceDecorator(coreService, mockErrorLogger.Object);
        data.Add(errorHandlingDecorator);

        // Validation + Error handling (stacked decorators)
        var stackedDecorators = new ErrorHandlingVacationServiceDecorator(validationDecorator, mockErrorLogger.Object);
        data.Add(stackedDecorators);

        return data;
    }

    #endregion
}
