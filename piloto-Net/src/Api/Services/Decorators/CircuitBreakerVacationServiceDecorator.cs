using Polly;
using Polly.CircuitBreaker;
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.Services.Decorators;

/// <summary>
/// EN: Decorator that implements Circuit Breaker pattern using Polly.
/// EN: Prevents cascading failures by stopping requests to failing services temporarily.
/// EN: When too many failures occur, the circuit "opens" and fails fast without calling inner service.
/// EN: After a cooldown period, the circuit "half-opens" to test if the service has recovered.
///
/// ES: Decorador que implementa el patrón Circuit Breaker usando Polly.
/// ES: Previene fallos en cascada deteniendo temporalmente las peticiones a servicios que fallan.
/// ES: Cuando ocurren demasiados fallos, el circuito se "abre" y falla rápido sin llamar al servicio interno.
/// ES: Después de un período de enfriamiento, el circuito se "entreabre" para probar si el servicio se recuperó.
/// </summary>
/// <remarks>
/// Circuit States:
/// - Closed: Normal operation, requests pass through
/// - Open: Too many failures, requests fail immediately (fast-fail)
/// - Half-Open: Testing if service recovered, allowing limited requests
/// </remarks>
public class CircuitBreakerVacationServiceDecorator(
    IVacationService inner,
    ILogger<CircuitBreakerVacationServiceDecorator> logger) : IVacationService
{
    // EN: Circuit breaker policy configuration:
    // EN: - Opens after 5 consecutive failures (exceptionsAllowedBeforeBreaking)
    // EN: - Stays open for 30 seconds (durationOfBreak) before trying again
    // EN: - Only breaks on database/infrastructure errors, not validation errors
    //
    // ES: Configuración de política de circuit breaker:
    // ES: - Se abre después de 5 fallos consecutivos (exceptionsAllowedBeforeBreaking)
    // ES: - Permanece abierto 30 segundos (durationOfBreak) antes de reintentar
    // ES: - Solo se abre en errores de BD/infraestructura, no en errores de validación
    private readonly AsyncCircuitBreakerPolicy _circuitBreakerPolicy = Policy
        .Handle<Exception>(ex => IsInfrastructureError(ex))
        .CircuitBreakerAsync(
            exceptionsAllowedBeforeBreaking: 5,
            durationOfBreak: TimeSpan.FromSeconds(30),
            onBreak: (exception, duration) =>
            {
                logger.LogError(
                    exception,
                    "Circuit breaker OPENED due to repeated failures. Will stay open for {Duration}s. Error: {ErrorMessage}",
                    duration.TotalSeconds,
                    exception.Message);
            },
            onReset: () =>
            {
                logger.LogInformation(
                    "Circuit breaker CLOSED. Service has recovered and normal operation resumed.");
            },
            onHalfOpen: () =>
            {
                logger.LogInformation(
                    "Circuit breaker HALF-OPEN. Testing if service has recovered by allowing next request.");
            });

    /// <summary>
    /// EN: Allocates a single vacation day with circuit breaker protection.
    /// EN: If circuit is open, fails immediately with BrokenCircuitException.
    /// ES: Asigna un día individual de vacaciones con protección de circuit breaker.
    /// ES: Si el circuito está abierto, falla inmediatamente con BrokenCircuitException.
    /// </summary>
    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(
        DayRequest request,
        string? idempotencyKey = null,
        string? traceId = null,
        string? requestId = null)
    {
        try
        {
            return await _circuitBreakerPolicy.ExecuteAsync(async () =>
                await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId));
        }
        catch (BrokenCircuitException ex)
        {
            // EN: Circuit is open - service is unavailable, fail fast
            // ES: Circuito está abierto - servicio no disponible, fallar rápido
            logger.LogWarning(
                ex,
                "Circuit breaker is OPEN. Request rejected to prevent further strain on failing service.");

            return VacationError.ServiceUnavailable;
        }
    }

    /// <summary>
    /// EN: Allocates a full week (7 consecutive days) with circuit breaker protection.
    /// ES: Asigna una semana completa (7 días consecutivos) con protección de circuit breaker.
    /// </summary>
    public async Task<Either<Error, WeekAllocationResult>> AllocateWeekAsync(
        WeekRequest request,
        string? traceId = null,
        string? requestId = null)
    {
        try
        {
            return await _circuitBreakerPolicy.ExecuteAsync(async () =>
                await inner.AllocateWeekAsync(request, traceId, requestId));
        }
        catch (BrokenCircuitException ex)
        {
            logger.LogWarning(
                ex,
                "Circuit breaker is OPEN. Week allocation request rejected.");

            return VacationError.ServiceUnavailable;
        }
    }

    /// <summary>
    /// EN: Cleans up expired HELD slots with circuit breaker protection.
    /// ES: Limpia slots HELD expirados con protección de circuit breaker.
    /// </summary>
    public async Task<int> CleanupExpiredAsync()
    {
        try
        {
            return await _circuitBreakerPolicy.ExecuteAsync(async () =>
                await inner.CleanupExpiredAsync());
        }
        catch (BrokenCircuitException ex)
        {
            logger.LogWarning(
                ex,
                "Circuit breaker is OPEN. Cleanup operation skipped.");

            // EN: Return 0 to indicate no cleanup performed
            // ES: Retornar 0 para indicar que no se realizó limpieza
            return 0;
        }
    }

    /// <summary>
    /// EN: Determines if an exception represents an infrastructure/service failure
    /// EN: that should count towards opening the circuit breaker.
    /// EN: Validation errors and business logic errors do NOT open the circuit.
    ///
    /// ES: Determina si una excepción representa un fallo de infraestructura/servicio
    /// ES: que debe contar para abrir el circuit breaker.
    /// ES: Errores de validación y lógica de negocio NO abren el circuito.
    /// </summary>
    /// <param name="ex">The exception to evaluate.</param>
    /// <returns>True if the error should count towards circuit breaking, false otherwise.</returns>
    private static bool IsInfrastructureError(Exception ex)
    {
        return ex switch
        {
            // EN: Generic timeout errors (includes TimeoutException and RedisTimeoutException)
            // ES: Errores genéricos de timeout (incluye TimeoutException y RedisTimeoutException)
            TimeoutException => true,

            // EN: Database failures (PostgreSQL)
            // ES: Fallos de base de datos (PostgreSQL)
            Npgsql.NpgsqlException => true,

            // EN: Redis connection failures
            // ES: Fallos de conexión a Redis
            StackExchange.Redis.RedisConnectionException => true,

            // EN: Network/IO failures
            // ES: Fallos de red/IO
            System.Net.Sockets.SocketException => true,
            System.IO.IOException => true,

            // EN: For any other exception, default to NOT opening circuit (fail-safe approach)
            // EN: This includes validation errors, business logic errors, etc.
            // ES: Para cualquier otra excepción, por defecto NO abrir circuito (enfoque fail-safe)
            // ES: Esto incluye errores de validación, errores de lógica de negocio, etc.
            _ => false
        };
    }
}
