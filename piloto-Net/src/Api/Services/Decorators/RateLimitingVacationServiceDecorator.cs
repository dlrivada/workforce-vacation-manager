using Polly;
using Polly.RateLimit;
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that implements rate limiting using Polly to prevent system overload.
/// EN: Limits the number of concurrent requests to prevent resource exhaustion.
/// EN: When rate limit is exceeded, rejects requests immediately with 429 Too Many Requests.
///
/// ES: Decorador que implementa limitación de tasa usando Polly para prevenir sobrecarga del sistema.
/// ES: Limita el número de peticiones concurrentes para prevenir agotamiento de recursos.
/// ES: Cuando se excede el límite, rechaza peticiones inmediatamente con 429 Too Many Requests.
/// </summary>
/// <remarks>
/// Rate Limiting Strategy:
/// - Protects backend resources (database, cache) from overload
/// - Ensures fair resource distribution among clients
/// - Prevents denial of service (intentional or accidental)
/// - Complements circuit breaker (rate limit = proactive, circuit breaker = reactive)
///
/// Configuration:
/// - Max 100 concurrent executions
/// - When limit exceeded, fail fast (no queuing)
/// - Returns RateLimitExceeded error instead of throwing exception
/// </remarks>
public class RateLimitingVacationServiceDecorator(
    IVacationService inner,
    ILogger<RateLimitingVacationServiceDecorator> logger) : IVacationService
{
    // EN: Rate limit policy configuration:
    // EN: - Allows maximum 100 concurrent executions
    // EN: - When limit exceeded, reject immediately (no retry suggested)
    // EN: - This protects database and Redis from overload
    //
    // ES: Configuración de política de rate limiting:
    // ES: - Permite máximo 100 ejecuciones concurrentes
    // ES: - Cuando se excede límite, rechazar inmediatamente (sin sugerir reintento)
    // ES: - Esto protege la base de datos y Redis de sobrecarga
    private readonly AsyncRateLimitPolicy _rateLimitPolicy = Policy
        .RateLimitAsync(
            numberOfExecutions: 100,
            perTimeSpan: TimeSpan.FromSeconds(1),
            maxBurst: 20); // Allow bursts up to 20 requests

    /// <summary>
    /// EN: Allocates a single vacation day with rate limiting protection.
    /// EN: If rate limit exceeded, fails immediately with RateLimitExceeded error.
    /// ES: Asigna un día individual de vacaciones con protección de rate limiting.
    /// ES: Si se excede el límite, falla inmediatamente con error RateLimitExceeded.
    /// </summary>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        try
        {
            return await _rateLimitPolicy.ExecuteAsync(async () =>
                await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId));
        }
        catch (RateLimitRejectedException ex)
        {
            // EN: Rate limit exceeded - too many concurrent requests
            // ES: Límite de tasa excedido - demasiadas peticiones concurrentes
            logger.LogWarning(
                ex,
                "Rate limit exceeded for day allocation. Request rejected. RetryAfter: {RetryAfter}",
                ex.RetryAfter);

            return VacationError.RateLimitExceeded;
        }
    }

    /// <summary>
    /// EN: Allocates a full week (7 consecutive days) with rate limiting protection.
    /// ES: Asigna una semana completa (7 días consecutivos) con protección de rate limiting.
    /// </summary>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        try
        {
            return await _rateLimitPolicy.ExecuteAsync(async () =>
                await inner.AllocateWeekAsync(request, traceId, requestId));
        }
        catch (RateLimitRejectedException ex)
        {
            logger.LogWarning(
                ex,
                "Rate limit exceeded for week allocation. Request rejected. RetryAfter: {RetryAfter}",
                ex.RetryAfter);

            return VacationError.RateLimitExceeded;
        }
    }

    /// <summary>
    /// EN: Cleans up expired HELD slots with rate limiting protection.
    /// EN: Cleanup is typically called by scheduled jobs, so rate limiting is less critical here.
    /// ES: Limpia slots HELD expirados con protección de rate limiting.
    /// ES: Cleanup es típicamente llamado por trabajos programados, así que rate limiting es menos crítico aquí.
    /// </summary>
    public async Task<int> CleanupExpiredAsync()
    {
        try
        {
            return await _rateLimitPolicy.ExecuteAsync(async () =>
                await inner.CleanupExpiredAsync());
        }
        catch (RateLimitRejectedException ex)
        {
            logger.LogWarning(
                ex,
                "Rate limit exceeded for cleanup operation. Operation skipped. RetryAfter: {RetryAfter}",
                ex.RetryAfter);

            // EN: Return 0 to indicate no cleanup performed due to rate limiting
            // ES: Retornar 0 para indicar que no se realizó limpieza debido a rate limiting
            return 0;
        }
    }
}
