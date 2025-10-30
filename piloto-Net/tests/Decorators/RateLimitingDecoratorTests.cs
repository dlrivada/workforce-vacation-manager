using System;
using System.Collections.Generic;
using System.Linq;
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
/// Tests for RateLimitingVacationServiceDecorator to verify rate limiting behavior.
/// Target: Increase coverage from 40.9% to 80%+
/// </summary>
public class RateLimitingDecoratorTests
{
    private readonly Mock<IVacationService> _mockInner;
    private readonly Mock<ILogger<RateLimitingVacationServiceDecorator>> _mockLogger;
    private readonly RateLimitingVacationServiceDecorator _decorator;

    public RateLimitingDecoratorTests()
    {
        _mockInner = new Mock<IVacationService>();
        _mockLogger = new Mock<ILogger<RateLimitingVacationServiceDecorator>>();
        _decorator = new RateLimitingVacationServiceDecorator(_mockInner.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task AllocateDayAsync_WithinRateLimit_Succeeds()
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
        result.IfRight(r => Assert.Equal(123, r.SlotId));
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Once);
    }

    [Fact]
    public async Task AllocateDayAsync_WithIdempotencyKey_PassesThrough()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));
        var idempotencyKey = "test-key-123";

        _mockInner.Setup(s => s.AllocateDayAsync(request, idempotencyKey, null, null))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request, idempotencyKey);

        // Assert
        Assert.True(result.IsRight);
        _mockInner.Verify(s => s.AllocateDayAsync(request, idempotencyKey, null, null), Times.Once);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithinRateLimit_Succeeds()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, WeekAllocationResult>(new WeekAllocationResult(
            true, "SUCCESS", "2026-01-15", new List<WeekSlot> { new WeekSlot("2026-01-15", 1) }));

        _mockInner.Setup(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsRight);
        _mockInner.Verify(s => s.AllocateWeekAsync(request, null, null), Times.Once);
    }

    [Fact]
    public async Task CleanupExpiredAsync_WithinRateLimit_Succeeds()
    {
        // Arrange
        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ReturnsAsync(5);

        // Act
        var result = await _decorator.CleanupExpiredAsync();

        // Assert
        Assert.Equal(5, result);
        _mockInner.Verify(s => s.CleanupExpiredAsync(), Times.Once);
    }

    [Fact]
    public async Task AllocateDayAsync_MultipleConcurrentCalls_AllSucceedWithinLimit()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(successResult);

        // Act - Make 10 concurrent calls (well within the 100 limit)
        var tasks = Enumerable.Range(0, 10)
            .Select(_ => _decorator.AllocateDayAsync(request))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        // Assert - All should succeed
        Assert.All(results, r => Assert.True(r.IsRight));
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Exactly(10));
    }

    [Fact]
    public async Task AllocateDayAsync_InnerServiceFails_ErrorPropagates()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var errorResult = Left<Error, AllocationResult>(Error.New("FULL", "No slots available"));

        _mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(errorResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        var errorMsg = "";
        result.IfLeft(err => errorMsg = err.Message);
        Assert.Contains("FULL", errorMsg);
    }

    [Fact]
    public async Task AllocateWeekAsync_InnerServiceFails_ErrorPropagates()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var errorResult = Left<Error, WeekAllocationResult>(Error.New("FULL", "Some days are full"));

        _mockInner.Setup(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ReturnsAsync(errorResult);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        var errorMsg2 = "";
        result.IfLeft(err => errorMsg2 = err.Message);
        Assert.Contains("FULL", errorMsg2);
    }

    [Fact]
    public async Task CleanupExpiredAsync_ReturnsZero_WhenNothingToCleanup()
    {
        // Arrange
        _mockInner.Setup(s => s.CleanupExpiredAsync())
            .ReturnsAsync(0);

        // Act
        var result = await _decorator.CleanupExpiredAsync();

        // Assert
        Assert.Equal(0, result);
    }
}
