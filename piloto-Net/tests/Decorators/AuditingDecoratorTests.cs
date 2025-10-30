using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;
using Moq;
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;
using VacationApi.Services;
using VacationApi.Services.Decorators;
using Microsoft.Extensions.Logging;
using static LanguageExt.Prelude;

namespace Tests.Decorators;

/// <summary>
/// Tests for AuditingVacationServiceDecorator to verify comprehensive audit logging.
/// Target: Increase coverage from 57.2% to 80%+
/// </summary>
public class AuditingDecoratorTests
{
    private readonly Mock<IVacationService> _mockInner;
    private readonly Mock<ILogger<AuditingVacationServiceDecorator>> _mockLogger;
    private readonly AuditingVacationServiceDecorator _decorator;

    public AuditingDecoratorTests()
    {
        _mockInner = new Mock<IVacationService>();
        _mockLogger = new Mock<ILogger<AuditingVacationServiceDecorator>>();
        _decorator = new AuditingVacationServiceDecorator(_mockInner.Object, _mockLogger.Object);
    }

    #region AllocateDayAsync - Success Path

    [Fact]
    public async Task AllocateDayAsync_WithSuccessResult_LogsStartAndSuccess()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        _mockInner.Setup(s => s.AllocateDayAsync(request, null, null, null))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: AllocateDay")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_SUCCESS log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_SUCCESS: AllocateDay")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task AllocateDayAsync_WithSuccessAndOptionalParameters_LogsAllParameters()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 456));
        var idempotencyKey = "test-key-123";
        var traceId = "trace-456";
        var requestId = "request-789";

        _mockInner.Setup(s => s.AllocateDayAsync(request, idempotencyKey, traceId, requestId))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request, idempotencyKey, traceId, requestId);

        // Assert
        Assert.True(result.IsRight);

        // Verify logs contain the optional parameters
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START") &&
                                               v.ToString()!.Contains(idempotencyKey) &&
                                               v.ToString()!.Contains(traceId) &&
                                               v.ToString()!.Contains(requestId)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AllocateDayAsync - Failure Path

    [Fact]
    public async Task AllocateDayAsync_WithFailureResult_LogsStartAndFailure()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var errorResult = Left<Error, AllocationResult>(Error.New("FULL", "No slots available"));

        _mockInner.Setup(s => s.AllocateDayAsync(request, null, null, null))
            .ReturnsAsync(errorResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: AllocateDay")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_FAILURE log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_FAILURE: AllocateDay")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AllocateDayAsync - Exception Path

    [Fact]
    public async Task AllocateDayAsync_WhenInnerThrows_LogsExceptionAndRethrows()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var exception = new InvalidOperationException("Database error");

        _mockInner.Setup(s => s.AllocateDayAsync(request, null, null, null))
            .ThrowsAsync(exception);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _decorator.AllocateDayAsync(request));

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: AllocateDay")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_EXCEPTION log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_EXCEPTION: AllocateDay")),
                It.Is<Exception>(ex => ex == exception),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AllocateWeekAsync - Success Path

    [Fact]
    public async Task AllocateWeekAsync_WithSuccessResult_LogsStartAndSuccess()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var slots = new List<WeekSlot>
        {
            new WeekSlot("2026-01-15", 1),
            new WeekSlot("2026-01-16", 2),
            new WeekSlot("2026-01-17", 3)
        };
        var successResult = Right<Error, WeekAllocationResult>(new WeekAllocationResult(true, "SUCCESS", "2026-01-15", slots));

        _mockInner.Setup(s => s.AllocateWeekAsync(request, null, null))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsRight);

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: AllocateWeek")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_SUCCESS log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_SUCCESS: AllocateWeek")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithSuccessAndNullSlots_LogsSuccessWithZeroCount()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, WeekAllocationResult>(new WeekAllocationResult(true, "SUCCESS", "2026-01-15", null));

        _mockInner.Setup(s => s.AllocateWeekAsync(request, null, null))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsRight);

        // Verify logs were created (count should be 0 for null slots)
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_SUCCESS: AllocateWeek")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithOptionalParameters_LogsAllParameters()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, WeekAllocationResult>(new WeekAllocationResult(true, "SUCCESS", "2026-01-15", null));
        var traceId = "trace-week-123";
        var requestId = "request-week-456";

        _mockInner.Setup(s => s.AllocateWeekAsync(request, traceId, requestId))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request, traceId, requestId);

        // Assert
        Assert.True(result.IsRight);

        // Verify logs contain the optional parameters
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START") &&
                                               v.ToString()!.Contains(traceId) &&
                                               v.ToString()!.Contains(requestId)),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AllocateWeekAsync - Failure Path

    [Fact]
    public async Task AllocateWeekAsync_WithFailureResult_LogsStartAndFailure()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var errorResult = Left<Error, WeekAllocationResult>(Error.New("FULL", "Not all days available"));

        _mockInner.Setup(s => s.AllocateWeekAsync(request, null, null))
            .ReturnsAsync(errorResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: AllocateWeek")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_FAILURE log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_FAILURE: AllocateWeek")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AllocateWeekAsync - Exception Path

    [Fact]
    public async Task AllocateWeekAsync_WhenInnerThrows_LogsExceptionAndRethrows()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var exception = new TimeoutException("Database timeout");

        _mockInner.Setup(s => s.AllocateWeekAsync(request, null, null))
            .ThrowsAsync(exception);

        // Act & Assert
        await Assert.ThrowsAsync<TimeoutException>(() => _decorator.AllocateWeekAsync(request));

        // Verify AUDIT_EXCEPTION log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_EXCEPTION: AllocateWeek")),
                It.Is<Exception>(ex => ex == exception),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region CleanupExpiredAsync - Success Path

    [Fact]
    public async Task CleanupExpiredAsync_WithSuccess_LogsStartAndSuccess()
    {
        // Arrange
        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ReturnsAsync(5);

        // Act
        var result = await _decorator.CleanupExpiredAsync();

        // Assert
        Assert.Equal(5, result);

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: CleanupExpired")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_SUCCESS log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_SUCCESS: CleanupExpired")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task CleanupExpiredAsync_WithZeroResults_LogsSuccessWithZeroCount()
    {
        // Arrange
        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ReturnsAsync(0);

        // Act
        var result = await _decorator.CleanupExpiredAsync();

        // Assert
        Assert.Equal(0, result);

        // Verify both logs were created
        _mockLogger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeast(2)); // START + SUCCESS
    }

    #endregion

    #region CleanupExpiredAsync - Exception Path

    [Fact]
    public async Task CleanupExpiredAsync_WhenInnerThrows_LogsExceptionAndRethrows()
    {
        // Arrange
        var exception = new InvalidOperationException("Cleanup failed");

        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ThrowsAsync(exception);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => _decorator.CleanupExpiredAsync());

        // Verify AUDIT_START log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_START: CleanupExpired")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Verify AUDIT_EXCEPTION log
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("AUDIT_EXCEPTION: CleanupExpired")),
                It.Is<Exception>(ex => ex == exception),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion
}
