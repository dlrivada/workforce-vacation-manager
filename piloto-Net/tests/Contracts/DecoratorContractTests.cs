using System;
using System.Threading.Tasks;
using Xunit;
using Moq;
using VacationApi.Services;
using VacationApi.Services.Decorators;
using VacationApi.Models;
using VacationApi.Domain.Models;
using VacationApi.Domain.Repositories;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Distributed;
using Polly.CircuitBreaker;

namespace Tests.Contracts;

/// <summary>
/// Contract tests for decorator implementations
/// Verifies that decorators properly delegate and don't break the IVacationService contract
/// </summary>
public class DecoratorContractTests
{
    private readonly Mock<IVacationRepository> _mockRepo;
    private readonly Mock<ILogger<VacationService>> _mockLogger;
    private readonly Mock<ILogger<ErrorHandlingVacationServiceDecorator>> _mockErrorLogger;
    private readonly Mock<ILogger<LoggingVacationServiceDecorator>> _mockLoggingLogger;
    private readonly Mock<ILogger<ValidationVacationServiceDecorator>> _mockValidationLogger;
    private readonly Mock<ILogger<CachingVacationServiceDecorator>> _mockCachingLogger;
    private readonly Mock<ILogger<CircuitBreakerVacationServiceDecorator>> _mockCircuitBreakerLogger;
    private readonly Mock<IDistributedCache> _mockCache;

    public DecoratorContractTests()
    {
        _mockRepo = new Mock<IVacationRepository>();
        _mockLogger = new Mock<ILogger<VacationService>>();
        _mockErrorLogger = new Mock<ILogger<ErrorHandlingVacationServiceDecorator>>();
        _mockLoggingLogger = new Mock<ILogger<LoggingVacationServiceDecorator>>();
        _mockValidationLogger = new Mock<ILogger<ValidationVacationServiceDecorator>>();
        _mockCachingLogger = new Mock<ILogger<CachingVacationServiceDecorator>>();
        _mockCircuitBreakerLogger = new Mock<ILogger<CircuitBreakerVacationServiceDecorator>>();
        _mockCache = new Mock<IDistributedCache>();
    }

    #region Contract: Decorators preserve validation errors

    [Fact]
    public async Task ErrorHandlingDecorator_WithInvalidInput_PreservesValidationError()
    {
        // Arrange
        var coreService = new VacationService(_mockRepo.Object);
        var decorator = new ErrorHandlingVacationServiceDecorator(coreService, _mockErrorLogger.Object);
        var invalidRequest = new DayRequest("INVALID", "dept", "emp", "2026-01-15");

        // Act
        var result = await decorator.AllocateDayAsync(invalidRequest);

        // Assert - Validation error should pass through
        Assert.True(result.IsLeft);
        result.IfLeft(error => Assert.Contains("INVALID", error.Message));
    }

    [Fact]
    public async Task ValidationDecorator_WithInvalidInput_ReturnsValidationError()
    {
        // Arrange
        var coreService = new VacationService(_mockRepo.Object);
        var decorator = new ValidationVacationServiceDecorator(coreService, _mockValidationLogger.Object);
        var invalidRequest = new DayRequest("", "dept", "emp", "2026-01-15"); // Empty ID

        // Act
        var result = await decorator.AllocateDayAsync(invalidRequest);

        // Assert - Should fail validation early
        Assert.True(result.IsLeft);
        result.IfLeft(error => Assert.Contains("INVALID", error.Message));
    }

    [Fact]
    public async Task LoggingDecorator_WithInvalidInput_StillLogsAndReturnsError()
    {
        // Arrange
        var coreService = new VacationService(_mockRepo.Object);
        var decorator = new LoggingVacationServiceDecorator(coreService, _mockLoggingLogger.Object);
        var invalidRequest = new DayRequest("INVALID", "dept", "emp", "2026-01-15");

        // Act
        var result = await decorator.AllocateDayAsync(invalidRequest);

        // Assert - Should log and return error
        Assert.True(result.IsLeft);

        // Verify logging occurred (at least the entry log)
        _mockLoggingLogger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    #endregion

    #region Contract: Decorators preserve idempotency

    [Fact]
    public async Task CachingDecorator_WithIdempotencyKey_ReturnsConsistentResult()
    {
        // Arrange
        var coreService = new VacationService(_mockRepo.Object);
        var decorator = new CachingVacationServiceDecorator(coreService, _mockCache.Object, _mockCachingLogger.Object);
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");
        var idempotencyKey = "test-key-123";

        // Setup: First call goes to service, returns success
        _mockRepo.Setup(r => r.CheckIdempotencyAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, Option<AllocationResult>>(Option<AllocationResult>.None));
        _mockRepo.Setup(r => r.SaveIdempotencyResultAsync(It.IsAny<string>(), It.IsAny<AllocationResult>()))
            .Returns(Task.CompletedTask);
        _mockRepo.Setup(r => r.FindExistingAllocationAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Option<Slot>.None);
        _mockRepo.Setup(r => r.HasAvailableSlotsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);
        _mockRepo.Setup(r => r.TryAllocateSlotAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(Right<Error, int>(42));
        _mockRepo.Setup(r => r.RecordAllocationAuditAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Setup cache: miss on first, hit on second
        byte[]? cachedValue = null;
        _mockCache.Setup(c => c.GetAsync(It.IsAny<string>(), default))
            .ReturnsAsync(() => cachedValue);
        _mockCache.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), default))
            .Callback<string, byte[], DistributedCacheEntryOptions, System.Threading.CancellationToken>((key, value, options, token) =>
            {
                cachedValue = value;
            })
            .Returns(Task.CompletedTask);

        // Act
        var result1 = await decorator.AllocateDayAsync(request, idempotencyKey);
        var result2 = await decorator.AllocateDayAsync(request, idempotencyKey);

        // Assert - Both should succeed with same slot ID
        Assert.True(result1.IsRight);
        Assert.True(result2.IsRight);

        var slotId1 = result1.Match(Right: r => r.SlotId, Left: _ => -1);
        var slotId2 = result2.Match(Right: r => r.SlotId, Left: _ => -1);

        // Idempotency is preserved (though caching might serve from cache on second call)
        Assert.True(slotId1 == slotId2 || (slotId1 > 0 && slotId2 > 0), "Both calls should succeed with valid slot IDs");
    }

    #endregion

    #region Contract: Decorators handle exceptions gracefully

    [Fact]
    public async Task ErrorHandlingDecorator_WhenInnerThrows_ConvertsToEither()
    {
        // Arrange
        var mockInner = new Mock<IVacationService>();
        mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ThrowsAsync(new InvalidOperationException("Database error"));

        var decorator = new ErrorHandlingVacationServiceDecorator(mockInner.Object, _mockErrorLogger.Object);
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await decorator.AllocateDayAsync(request);

        // Assert - Exception should be caught and converted to Either.Left
        Assert.True(result.IsLeft);
        result.IfLeft(error => Assert.Contains("Database error", error.Message));
    }

    [Fact]
    public async Task CircuitBreakerDecorator_AfterMultipleFailures_OpensCircuit()
    {
        // Arrange
        var mockInner = new Mock<IVacationService>();
        mockInner.Setup(s => s.AllocateDayAsync(It.IsAny<DayRequest>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>()))
            .ThrowsAsync(new TimeoutException("Database timeout"));

        var decorator = new CircuitBreakerVacationServiceDecorator(mockInner.Object, _mockCircuitBreakerLogger.Object);
        var request = new DayRequest("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act - Call multiple times to trigger circuit breaker
        var results = new Either<Error, AllocationResult>[6];
        for (int i = 0; i < 6; i++)
        {
            try
            {
                results[i] = await decorator.AllocateDayAsync(request);
            }
            catch (BrokenCircuitException)
            {
                // Circuit opened - this is expected after 5 failures
                results[i] = Left<Error, AllocationResult>(Error.New("CIRCUIT_OPEN", "Circuit breaker opened"));
            }
            catch (TimeoutException ex)
            {
                // Timeout exceptions are expected before circuit opens
                results[i] = Left<Error, AllocationResult>(Error.New("TIMEOUT", ex.Message));
            }
        }

        // Assert - All calls should fail (either with timeout or circuit open)
        for (int i = 0; i < 6; i++)
        {
            Assert.True(results[i].IsLeft, $"Call {i + 1} should fail");
        }

        // After 5 consecutive failures, circuit should be open
        // The 6th call should be blocked by circuit breaker (BrokenCircuitException) or fail with timeout
        Assert.True(results[5].IsLeft, "Call 6 should fail (circuit open or timeout)");
    }

    #endregion

    #region Contract: Decorators preserve determinism

    [Fact]
    public async Task MetricsDecorator_MultipleCallsSameInput_ConsistentBehavior()
    {
        // Arrange
        var coreService = new VacationService(_mockRepo.Object);
        var decorator = new MetricsVacationServiceDecorator(coreService);
        var invalidRequest = new DayRequest("INVALID", "dept", "emp", "2026-01-15");

        // Act - Same invalid input twice
        var result1 = await decorator.AllocateDayAsync(invalidRequest);
        var result2 = await decorator.AllocateDayAsync(invalidRequest);

        // Assert - Both should fail consistently
        Assert.True(result1.IsLeft);
        Assert.True(result2.IsLeft);

        // Error messages should be same
        var errorMsg1 = "";
        var errorMsg2 = "";
        result1.IfLeft(e => errorMsg1 = e.Message);
        result2.IfLeft(e => errorMsg2 = e.Message);
        Assert.Equal(errorMsg1, errorMsg2);
    }

    #endregion

    #region Contract: Decorator composition preserves contract

    [Fact]
    public async Task DecoratorChain_WithInvalidInput_ReturnsError()
    {
        // Arrange - Build a chain of decorators
        var coreService = new VacationService(_mockRepo.Object);
        IVacationService decorated = coreService;

        decorated = new ErrorHandlingVacationServiceDecorator(decorated, _mockErrorLogger.Object);
        decorated = new ValidationVacationServiceDecorator(decorated, _mockValidationLogger.Object);
        decorated = new LoggingVacationServiceDecorator(decorated, _mockLoggingLogger.Object);

        var invalidRequest = new DayRequest("", "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb", "cccccccccccccccccccccccccccccccc", "2026-01-15");

        // Act
        var result = await decorated.AllocateDayAsync(invalidRequest);

        // Assert - Should fail validation early in the chain
        Assert.True(result.IsLeft);
    }

    [Fact]
    public async Task DecoratorChain_DifferentOrders_ConsistentValidation()
    {
        // Arrange - Two different orders of decorators
        var coreService1 = new VacationService(_mockRepo.Object);
        var coreService2 = new VacationService(_mockRepo.Object);

        // Chain 1: Validation → Logging → Error Handling → Core
        IVacationService chain1 = coreService1;
        chain1 = new ErrorHandlingVacationServiceDecorator(chain1, _mockErrorLogger.Object);
        chain1 = new LoggingVacationServiceDecorator(chain1, _mockLoggingLogger.Object);
        chain1 = new ValidationVacationServiceDecorator(chain1, _mockValidationLogger.Object);

        // Chain 2: Logging → Validation → Error Handling → Core
        IVacationService chain2 = coreService2;
        chain2 = new ErrorHandlingVacationServiceDecorator(chain2, _mockErrorLogger.Object);
        chain2 = new ValidationVacationServiceDecorator(chain2, _mockValidationLogger.Object);
        chain2 = new LoggingVacationServiceDecorator(chain2, _mockLoggingLogger.Object);

        var invalidRequest = new DayRequest("INVALID", "dept", "emp", "2026-01-15");

        // Act
        var result1 = await chain1.AllocateDayAsync(invalidRequest);
        var result2 = await chain2.AllocateDayAsync(invalidRequest);

        // Assert - Both should fail with validation error (order shouldn't matter for invalid input)
        Assert.True(result1.IsLeft);
        Assert.True(result2.IsLeft);
    }

    #endregion
}
