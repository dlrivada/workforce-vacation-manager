using LanguageExt;
using LanguageExt.Common;

namespace VacationApi.Services;

/// <summary>
/// Factory for creating standardized errors during vacation allocation operations.
/// Uses LanguageExt Error type for railway-oriented programming.
/// </summary>
public static class VacationError
{
    /// <summary>Gets an error for invalid date format or out of range dates.</summary>
    public static Error InvalidDate => Error.New("INVALID_DATE", "Invalid date format or range");

    /// <summary>Gets an error for invalid ID format (must be 32-character hex string).</summary>
    public static Error InvalidId => Error.New("INVALID_ID", "Invalid GUID format");

    /// <summary>Gets an error when no vacation slots are available for the requested period.</summary>
    public static Error NoSlotsAvailable => Error.New("FULL", "No vacation slots available for the requested period");

    /// <summary>Gets an error when a single day allocation fails.</summary>
    public static Error AllocationFailed => Error.New("ALLOCATION_FAILED", "Failed to allocate vacation slot");

    /// <summary>Gets an error when week allocation fails (could not secure all 7 days).</summary>
    public static Error WeekAllocationFailed => Error.New("WEEK_ALLOCATION_FAILED", "Failed to allocate full week");

    /// <summary>
    /// Gets an error when the service is temporarily unavailable due to circuit breaker being open.
    /// Indicates that the underlying service (database, cache, etc.) is experiencing issues.
    /// </summary>
    public static Error ServiceUnavailable => Error.New("SERVICE_UNAVAILABLE", "Service temporarily unavailable. Please try again later.");

    /// <summary>
    /// Gets an error when rate limit is exceeded (too many concurrent requests).
    /// Client should back off and retry after a short delay.
    /// </summary>
    public static Error RateLimitExceeded => Error.New("RATE_LIMIT_EXCEEDED", "Too many requests. Please try again later.");

    /// <summary>
    /// Creates a database-related error with a custom message.
    /// </summary>
    /// <param name="message">Details about the database error.</param>
    /// <returns>Error with DATABASE_ERROR code.</returns>
    public static Error DatabaseError(string message) => Error.New("DATABASE_ERROR", message);

    /// <summary>
    /// Creates an error from an unexpected exception.
    /// </summary>
    /// <param name="ex">The exception that occurred.</param>
    /// <returns>Error wrapping the exception details.</returns>
    public static Error UnexpectedError(Exception ex) => Error.New(ex);
}
