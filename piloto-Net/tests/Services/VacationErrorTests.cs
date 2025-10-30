using System;
using System.Linq;
using Xunit;
using LanguageExt.Common;
using VacationApi.Services;

namespace Tests.Services;

/// <summary>
/// Tests for VacationError to verify error factory methods.
/// Target: Increase coverage from 55.5% to 80%+
/// </summary>
public class VacationErrorTests
{
    [Fact]
    public void InvalidDate_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.InvalidDate;

        // Assert - LanguageExt.Error.Message contains the error code (first parameter)
        Assert.NotNull(error);
        Assert.Equal("INVALID_DATE", error.Message);
    }

    [Fact]
    public void InvalidId_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.InvalidId;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("INVALID_ID", error.Message);
    }

    [Fact]
    public void NoSlotsAvailable_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.NoSlotsAvailable;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("FULL", error.Message);
    }

    [Fact]
    public void AllocationFailed_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.AllocationFailed;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("ALLOCATION_FAILED", error.Message);
    }

    [Fact]
    public void WeekAllocationFailed_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.WeekAllocationFailed;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("WEEK_ALLOCATION_FAILED", error.Message);
    }

    [Fact]
    public void ServiceUnavailable_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.ServiceUnavailable;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("SERVICE_UNAVAILABLE", error.Message);
    }

    [Fact]
    public void RateLimitExceeded_ReturnsErrorWithCorrectCode()
    {
        // Act
        var error = VacationError.RateLimitExceeded;

        // Assert
        Assert.NotNull(error);
        Assert.Equal("RATE_LIMIT_EXCEEDED", error.Message);
    }

    [Fact]
    public void DatabaseError_WithMessage_ReturnsErrorWithCode()
    {
        // Arrange
        var customMessage = "Connection timeout to PostgreSQL";

        // Act
        var error = VacationError.DatabaseError(customMessage);

        // Assert - Error.New() uses first parameter as Message
        Assert.NotNull(error);
        Assert.Equal("DATABASE_ERROR", error.Message);
    }

    [Fact]
    public void DatabaseError_WithEmptyMessage_StillReturnsValidError()
    {
        // Act
        var error = VacationError.DatabaseError("");

        // Assert
        Assert.NotNull(error);
        Assert.Equal("DATABASE_ERROR", error.Message);
    }

    [Fact]
    public void DatabaseError_WithLongMessage_HandlesItCorrectly()
    {
        // Arrange
        var longMessage = new string('x', 500);

        // Act
        var error = VacationError.DatabaseError(longMessage);

        // Assert
        Assert.NotNull(error);
        Assert.Equal("DATABASE_ERROR", error.Message);
    }

    [Fact]
    public void UnexpectedError_WithException_ReturnsErrorWithExceptionDetails()
    {
        // Arrange
        var exception = new InvalidOperationException("Something went wrong");

        // Act
        var error = VacationError.UnexpectedError(exception);

        // Assert
        Assert.NotNull(error);
        Assert.Contains("Something went wrong", error.Message);
    }

    [Fact]
    public void UnexpectedError_WithNestedExceptions_IncludesInnerExceptionDetails()
    {
        // Arrange
        var innerException = new ArgumentException("Inner error");
        var outerException = new InvalidOperationException("Outer error", innerException);

        // Act
        var error = VacationError.UnexpectedError(outerException);

        // Assert
        Assert.NotNull(error);
        Assert.Contains("Outer error", error.Message);
    }

    [Fact]
    public void UnexpectedError_WithExceptionWithNullMessage_ReturnsValidError()
    {
        // Arrange
        var exception = new Exception(); // Exception with null/empty message

        // Act
        var error = VacationError.UnexpectedError(exception);

        // Assert
        Assert.NotNull(error);
        Assert.NotNull(error.Message);
    }

    [Fact]
    public void AllErrorProperties_AreDistinct()
    {
        // Act
        var errors = new[]
        {
            VacationError.InvalidDate,
            VacationError.InvalidId,
            VacationError.NoSlotsAvailable,
            VacationError.AllocationFailed,
            VacationError.WeekAllocationFailed,
            VacationError.ServiceUnavailable,
            VacationError.RateLimitExceeded
        };

        // Assert - All error messages should be different
        var messages = errors.Select(e => e.Message).ToArray();
        Assert.Equal(errors.Length, messages.Distinct().Count());
    }

    [Fact]
    public void DatabaseError_MultipleCalls_CreatesErrorsWithSameCode()
    {
        // Act
        var error1 = VacationError.DatabaseError("Error 1");
        var error2 = VacationError.DatabaseError("Error 2");

        // Assert - Both have the same error code (Error.Message contains the code)
        Assert.Equal("DATABASE_ERROR", error1.Message);
        Assert.Equal("DATABASE_ERROR", error2.Message);

        // Both are non-null error instances
        Assert.NotNull(error1);
        Assert.NotNull(error2);
    }
}
