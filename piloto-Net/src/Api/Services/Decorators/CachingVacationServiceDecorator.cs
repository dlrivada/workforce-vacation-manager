using LanguageExt;
using LanguageExt.Common;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using VacationApi.Models;
using static LanguageExt.Prelude;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that adds distributed caching for idempotent operations
/// ES: Decorador que añade caché distribuida para operaciones idempotentes
/// </summary>
public class CachingVacationServiceDecorator(
    IVacationService inner,
    IDistributedCache cache,
    ILogger<CachingVacationServiceDecorator> logger) : IVacationService
{

    // EN: Cache TTL: 5 minutes for allocation results
    // ES: TTL de caché: 5 minutos para resultados de asignación
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        // EN: Only cache if idempotency key is provided
        // ES: Solo cachear si se proporciona clave de idempotencia
        if (string.IsNullOrEmpty(idempotencyKey))
        {
            return await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);
        }

        var cacheKey = $"alloc-day:{idempotencyKey}";

        // EN: Check cache first
        // ES: Verificar caché primero
        var cachedResult = await GetFromCacheAsync<AllocationResult>(cacheKey);
        if (cachedResult.IsSome)
        {
            logger.LogDebug("Cache hit for key: {CacheKey}", cacheKey);
            return cachedResult.Match(
                Some: result => Right<Error, AllocationResult>(result),
                None: () => VacationError.UnexpectedError(new Exception("Cache returned None")));
        }

        // EN: Cache miss - call inner service
        // ES: Fallo de caché - llamar servicio interno
        logger.LogDebug("Cache miss for key: {CacheKey}", cacheKey);
        var result = await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId);

        // EN: Cache successful results
        // ES: Cachear resultados exitosos
        await result.Match(
            Right: async r =>
            {
                await SetCacheAsync(cacheKey, r, CacheTtl);
                return unit;
            },
            Left: _ => Task.FromResult(unit));

        return result;
    }

    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        // EN: Week allocations typically don't have idempotency keys at service level
        // EN: (they use two-phase commit internally), so we don't cache them
        // ES: Asignaciones de semana típicamente no tienen claves de idempotencia a nivel de servicio
        // ES: (usan commit en dos fases internamente), así que no las cacheamos
        return await inner.AllocateWeekAsync(request, traceId, requestId);
    }

    public async Task<int> CleanupExpiredAsync()
    {
        // EN: Cleanup operations are not cacheable
        // ES: Operaciones de limpieza no son cacheables
        return await inner.CleanupExpiredAsync();
    }

    // ========================================================================
    // CACHE HELPERS - FUNCTIONAL STYLE
    // ========================================================================

    private async Task<Option<T>> GetFromCacheAsync<T>(string key)
    {
        try
        {
            var json = await cache.GetStringAsync(key);
            return string.IsNullOrEmpty(json)
                ? None
                : Some(JsonSerializer.Deserialize<T>(json)!);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to read from cache: {CacheKey}", key);
            return None;
        }
    }

    private async Task SetCacheAsync<T>(string key, T value, TimeSpan ttl)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            };
            await cache.SetStringAsync(key, json, options);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to write to cache: {CacheKey}", key);
        }
    }
}
