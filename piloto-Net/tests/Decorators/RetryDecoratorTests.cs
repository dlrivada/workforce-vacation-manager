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
using Npgsql;
using System.Net.Sockets;

namespace Tests.Decorators;

/// <summary>
/// Tests for RetryVacationServiceDecorator to verify retry logic with exponential backoff.
/// Target: Increase coverage from 28% to 80%+
/// </summary>
public class RetryDecoratorTests
{
    private readonly Mock<IVacationService> _mockInner;
    private readonly Mock<ILogger<RetryVacationServiceDecorator>> _mockLogger;
    private readonly RetryVacationServiceDecorator _decorator;

    public RetryDecoratorTests()
    {
        _mockInner = new Mock<IVacationService>();
        _mockLogger = new Mock<ILogger<RetryVacationServiceDecorator>>();
        _decorator = new RetryVacationServiceDecorator(_mockInner.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task AllocateDayAsync_WithTransientError_RetriesAndSucceeds()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        var callCount = 0;
        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount < 3)
                    throw new TimeoutException("Database timeout");
                return successResult;
            });

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);
        Assert.Equal(3, callCount); // Failed twice, succeeded on 3rd attempt
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Exactly(3));
    }

    [Fact]
    public async Task AllocateDayAsync_WithMultipleTransientErrors_RetriesMultipleTimes()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        var callCount = 0;
        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new TimeoutException("First timeout");
                if (callCount == 2)
                    throw new System.IO.IOException("Network error");
                return successResult;
            });

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);
        Assert.Equal(3, callCount); // Failed twice, succeeded on 3rd attempt
    }

    [Fact]
    public async Task AllocateDayAsync_WithSocketException_Retries()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        var callCount = 0;
        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new SocketException((int)SocketError.ConnectionRefused);
                return successResult;
            });

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task AllocateDayAsync_WithIOException_Retries()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        var callCount = 0;
        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new System.IO.IOException("Network error");
                return successResult;
            });

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task AllocateDayAsync_WithNonTransientError_DoesNotRetry()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ThrowsAsync(new ArgumentException("Invalid argument")); // Non-transient error

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _decorator.AllocateDayAsync(request));
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Once); // Should NOT retry
    }

    [Fact]
    public async Task AllocateDayAsync_ExhaustsRetries_ThrowsLastException()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ThrowsAsync(new TimeoutException("Persistent timeout"));

        // Act & Assert
        await Assert.ThrowsAsync<TimeoutException>(() => _decorator.AllocateDayAsync(request));
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Exactly(4)); // Initial + 3 retries
    }

    [Fact]
    public async Task AllocateWeekAsync_WithTransientError_RetriesAndSucceeds()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, WeekAllocationResult>(new WeekAllocationResult(
            true, "SUCCESS", "2026-01-15", new List<WeekSlot> { new WeekSlot("2026-01-15", 1) }));

        var callCount = 0;
        _mockInner.Setup(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new TimeoutException("Database timeout");
                return successResult;
            });

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsRight);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task CleanupExpiredAsync_WithTransientError_RetriesAndSucceeds()
    {
        // Arrange
        var callCount = 0;
        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ReturnsAsync(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new TimeoutException("Database timeout");
                return 5; // 5 slots cleaned
            });

        // Act
        var result = await _decorator.CleanupExpiredAsync();

        // Assert
        Assert.Equal(5, result);
        Assert.Equal(2, callCount);
    }

    [Fact]
    public async Task AllocateDayAsync_SucceedsOnFirstAttempt_NoRetry()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsRight);
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Once); // No retry needed
    }
}
