using System;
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
/// Tests for ValidationVacationServiceDecorator to verify cross-cutting validation.
/// Target: Increase coverage from 61% to 80%+
/// </summary>
public class ValidationDecoratorTests
{
    private readonly Mock<IVacationService> _mockInner;
    private readonly Mock<ILogger<ValidationVacationServiceDecorator>> _mockLogger;
    private readonly ValidationVacationServiceDecorator _decorator;

    public ValidationDecoratorTests()
    {
        _mockInner = new Mock<IVacationService>();
        _mockLogger = new Mock<ILogger<ValidationVacationServiceDecorator>>();
        _decorator = new ValidationVacationServiceDecorator(_mockInner.Object, _mockLogger.Object);
    }

    #region AllocateDayAsync - Valid Cases

    [Fact]
    public async Task AllocateDayAsync_WithValidRequest_PassesToInnerService()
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
        _mockInner.Verify(s => s.AllocateDayAsync(request, null, null, null), Times.Once);
    }

    [Fact]
    public async Task AllocateDayAsync_WithValidOptionalParameters_PassesToInnerService()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));
        var idempotencyKey = "test-key-123";
        var traceId = "trace-123";
        var requestId = "request-123";

        _mockInner.Setup(s => s.AllocateDayAsync(request, idempotencyKey, traceId, requestId))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request, idempotencyKey, traceId, requestId);

        // Assert
        Assert.True(result.IsRight);
        _mockInner.Verify(s => s.AllocateDayAsync(request, idempotencyKey, traceId, requestId), Times.Once);
    }

    #endregion

    #region AllocateDayAsync - Null Request

    [Fact]
    public async Task AllocateDayAsync_WithNullRequest_ReturnsInvalidIdError()
    {
        // Act
        var result = await _decorator.AllocateDayAsync(null!);

        // Assert
        Assert.True(result.IsLeft);
        var errorMsg = "";
        result.IfLeft(err => errorMsg = err.Message);
        Assert.Contains("INVALID", errorMsg);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateDayAsync - ID Validation

    [Fact]
    public async Task AllocateDayAsync_WithEmptyPeriodId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new DayRequest("", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithWhitespacePeriodId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new DayRequest("   ", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithExcessivelyLongPeriodId_ReturnsInvalidIdError()
    {
        // Arrange - ID longer than MaxIdLength (64 characters)
        var longId = new string('a', 65);
        var request = new DayRequest(longId, "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithEmptyDeptId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithEmptyEmployeeId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateDayAsync - Date Validation

    [Fact]
    public async Task AllocateDayAsync_WithEmptyDay_ReturnsInvalidDateError()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithWhitespaceDay_ReturnsInvalidDateError()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "   ");

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithExcessivelyLongDay_ReturnsInvalidDateError()
    {
        // Arrange - Date longer than MaxDateLength (32 characters)
        var longDate = new string('2', 33);
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", longDate);

        // Act
        var result = await _decorator.AllocateDayAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateDayAsync - Optional Parameter Validation

    [Fact]
    public async Task AllocateDayAsync_WithExcessivelyLongIdempotencyKey_ReturnsInvalidIdError()
    {
        // Arrange - Longer than MaxIdempotencyKeyLength (128 characters)
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var longKey = new string('x', 129);

        // Act
        var result = await _decorator.AllocateDayAsync(request, longKey);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithWhitespaceOnlyIdempotencyKey_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateDayAsync(request, "   ");

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithExcessivelyLongTraceId_ReturnsInvalidIdError()
    {
        // Arrange - Longer than MaxTraceIdLength (128 characters)
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var longTraceId = new string('t', 129);

        // Act
        var result = await _decorator.AllocateDayAsync(request, null, longTraceId);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithExcessivelyLongRequestId_ReturnsInvalidIdError()
    {
        // Arrange - Longer than MaxTraceIdLength (128 characters)
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var longRequestId = new string('r', 129);

        // Act
        var result = await _decorator.AllocateDayAsync(request, null, null, longRequestId);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateDayAsync_WithEmptyStringOptionalParameters_PassesToInnerService()
    {
        // Arrange - Empty strings should be treated as null (valid)
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var successResult = Right<Error, AllocationResult>(new AllocationResult(true, "SUCCESS", 123));

        _mockInner.Setup(s => s.AllocateDayAsync(request, "", "", ""))
            .ReturnsAsync(successResult);

        // Act
        var result = await _decorator.AllocateDayAsync(request, "", "", "");

        // Assert
        Assert.True(result.IsRight);
        _mockInner.Verify(s => s.AllocateDayAsync(request, "", "", ""), Times.Once);
    }

    #endregion

    #region AllocateWeekAsync - Valid Cases

    [Fact]
    public async Task AllocateWeekAsync_WithValidRequest_PassesToInnerService()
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
        _mockInner.Verify(s => s.AllocateWeekAsync(request, null, null), Times.Once);
    }

    #endregion

    #region AllocateWeekAsync - Null Request

    [Fact]
    public async Task AllocateWeekAsync_WithNullRequest_ReturnsInvalidIdError()
    {
        // Act
        var result = await _decorator.AllocateWeekAsync(null!);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateWeekAsync - ID Validation

    [Fact]
    public async Task AllocateWeekAsync_WithEmptyPeriodId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new WeekRequest("", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithExcessivelyLongEmployeeId_ReturnsInvalidIdError()
    {
        // Arrange
        var longId = new string('e', 65);
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", longId, "2026-01-15");

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateWeekAsync - Date Validation

    [Fact]
    public async Task AllocateWeekAsync_WithEmptyStartDay_ReturnsInvalidDateError()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "");

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithExcessivelyLongStartDay_ReturnsInvalidDateError()
    {
        // Arrange
        var longDate = new string('2', 33);
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", longDate);

        // Act
        var result = await _decorator.AllocateWeekAsync(request);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region AllocateWeekAsync - Optional Parameter Validation

    [Fact]
    public async Task AllocateWeekAsync_WithExcessivelyLongTraceId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var longTraceId = new string('t', 129);

        // Act
        var result = await _decorator.AllocateWeekAsync(request, longTraceId);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task AllocateWeekAsync_WithExcessivelyLongRequestId_ReturnsInvalidIdError()
    {
        // Arrange
        var request = new WeekRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var longRequestId = new string('r', 129);

        // Act
        var result = await _decorator.AllocateWeekAsync(request, null, longRequestId);

        // Assert
        Assert.True(result.IsLeft);
        _mockInner.Verify(s => s.AllocateWeekAsync(It.IsAny<WeekRequest>(), It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    #endregion

    #region CleanupExpiredAsync

    [Fact]
    public async Task CleanupExpiredAsync_PassesDirectlyToInnerService()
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

    #endregion
}
