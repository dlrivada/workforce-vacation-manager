using Polly;
using Polly.Retry;
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that adds retry logic with exponential backoff using Polly.
/// EN: Retries transient failures (database timeouts, network errors).
/// EN: Does NOT retry validation errors (INVALID_DATE, INVALID_ID) or business logic errors (FULL).
///
/// ES: Decorador que añade lógica de reintentos con backoff exponencial usando Polly.
/// ES: Reintenta fallos transitorios (timeouts de BD, errores de red).
/// ES: NO reintenta errores de validación (INVALID_DATE, INVALID_ID) ni errores de lógica de negocio (FULL).
/// </summary>
public class RetryVacationServiceDecorator(
    IVacationService inner,
    ILogger<RetryVacationServiceDecorator> logger) : IVacationService
{
    // EN: Retry policy: 3 attempts with exponential backoff (100ms, 200ms, 400ms)
    // EN: Only retries exceptions identified as transient (temporary) errors
    // ES: Política de reintentos: 3 intentos con backoff exponencial (100ms, 200ms, 400ms)
    // ES: Solo reintenta excepciones identificadas como errores transitorios (temporales)
    private readonly AsyncRetryPolicy _retryPolicy = Policy
        .Handle<Exception>(ex => IsTransientError(ex))
        .WaitAndRetryAsync(
            retryCount: 3,
            sleepDurationProvider: attempt => TimeSpan.FromMilliseconds(100 * Math.Pow(2, attempt - 1)),
            onRetry: (exception, timeSpan, retryCount, context) =>
            {
                logger.LogWarning(
                    exception,
                    "Retry attempt {RetryCount} after {Delay}ms due to transient error: {ErrorMessage}",
                    retryCount,
                    timeSpan.TotalMilliseconds,
                    exception.Message);
            });

    /// <summary>
    /// EN: Allocates a single vacation day with retry support for transient failures.
    /// ES: Asigna un día individual de vacaciones con soporte de reintentos para fallos transitorios.
    /// </summary>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
            await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId));
    }

    /// <summary>
    /// EN: Allocates a full week (7 consecutive days) with retry support for transient failures.
    /// ES: Asigna una semana completa (7 días consecutivos) con soporte de reintentos para fallos transitorios.
    /// </summary>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        return await _retryPolicy.ExecuteAsync(async () =>
            await inner.AllocateWeekAsync(request, traceId, requestId));
    }

    /// <summary>
    /// EN: Cleans up expired HELD slots with retry support.
    /// EN: Cleanup is idempotent, so safe to retry on transient failures.
    /// ES: Limpia slots HELD expirados con soporte de reintentos.
    /// ES: Cleanup es idempotente, así que es seguro reintentar en fallos transitorios.
    /// </summary>
    public async Task<int> CleanupExpiredAsync()
    {
        return await _retryPolicy.ExecuteAsync(async () =>
            await inner.CleanupExpiredAsync());
    }

    /// <summary>
    /// EN: Determines if an exception represents a transient (temporary) error that should be retried.
    /// EN: Transient errors: timeouts, connection failures, temporary unavailability.
    /// EN: Non-transient errors: validation failures, business logic errors, authentication failures.
    ///
    /// ES: Determina si una excepción representa un error transitorio (temporal) que debe reintentarse.
    /// ES: Errores transitorios: timeouts, fallos de conexión, indisponibilidad temporal.
    /// ES: Errores no transitorios: fallos de validación, errores de lógica de negocio, fallos de autenticación.
    /// </summary>
    /// <param name="ex">The exception to evaluate.</param>
    /// <returns>True if the error is transient and should be retried, false otherwise.</returns>
    private static bool IsTransientError(Exception ex)
    {
        return ex switch
        {
            // EN: Generic timeout errors (includes TimeoutException and RedisTimeoutException)
            // ES: Errores genéricos de timeout (incluye TimeoutException y RedisTimeoutException)
            TimeoutException => true,

            // EN: Database connection/timeout errors (PostgreSQL/Npgsql)
            // ES: Errores de conexión/timeout de base de datos (PostgreSQL/Npgsql)
            Npgsql.NpgsqlException npgsqlEx => npgsqlEx.IsTransient,

            // EN: Redis connection errors
            // ES: Errores de conexión a Redis
            StackExchange.Redis.RedisConnectionException => true,

            // EN: Generic transient network/IO errors
            // ES: Errores genéricos transitorios de red/IO
            System.Net.Http.HttpRequestException => true,
            System.Net.Sockets.SocketException => true,
            System.IO.IOException => true,

            // EN: For any other exception, default to NOT retrying (fail-safe approach)
            // EN: This includes: ArgumentException, InvalidOperationException, validation errors, etc.
            // ES: Para cualquier otra excepción, por defecto NO reintentar (enfoque fail-safe)
            // ES: Esto incluye: ArgumentException, InvalidOperationException, errores de validación, etc.
            _ => false
        };
    }
}
