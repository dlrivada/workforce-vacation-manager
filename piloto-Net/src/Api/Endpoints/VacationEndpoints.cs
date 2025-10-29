using Microsoft.AspNetCore.Mvc;
using VacationApi.Models;
using VacationApi.Services;
using VacationApi.CQRS;
using VacationApi.CQRS.Commands;
using LanguageExt;
using LanguageExt.Common;

namespace VacationApi.Endpoints;

/// <summary>
/// EN: Minimal API endpoints for vacation allocation
/// EN: Maps HTTP routes to service methods using ASP.NET Core route groups
/// ES: Endpoints de API minimal para asignación de vacaciones
/// ES: Mapea rutas HTTP a métodos de servicio usando grupos de rutas de ASP.NET Core
/// </summary>
public static class VacationEndpoints
{
    /// <summary>
    /// EN: Registers all vacation-related endpoints with the application
    /// EN: Uses route groups for clean URL organization
    /// ES: Registra todos los endpoints relacionados con vacaciones en la aplicación
    /// ES: Usa grupos de rutas para organización limpia de URLs
    /// </summary>
    public static void MapVacationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/requests").WithTags("Vacation Requests");

        // EN: Single day allocation endpoint
        // ES: Endpoint de asignación de día individual
        group.MapPost("/day", AllocateDay)
            .WithName("AllocateDay");

        // EN: Full week allocation endpoint
        // ES: Endpoint de asignación de semana completa
        group.MapPost("/week", AllocateWeek)
            .WithName("AllocateWeek");

        // EN: Cleanup expired HELD slots endpoint
        // ES: Endpoint de limpieza de slots HELD expirados
        group.MapDelete("/cleanup", CleanupExpired)
            .WithName("CleanupExpired");
    }

    /// <summary>
    /// EN: Handles single day vacation allocation requests
    /// EN: Supports idempotency via Idempotency-Key header for safe retries
    /// EN: Compatible with Node.js API contract (same request/response format)
    ///
    /// ES: Maneja solicitudes de asignación de vacaciones de un día
    /// ES: Soporta idempotencia vía header Idempotency-Key para reintentos seguros
    /// ES: Compatible con contrato de API de Node.js (mismo formato request/response)
    /// </summary>
    private static async Task<IResult> AllocateDay(
        [FromBody] DayRequest request,
        ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>> handler,
        ILogger<VacationService> logger,
        HttpContext context)
    {
        try
        {
            // EN: Extract correlation IDs from headers (for distributed tracing)
            // EN: Idempotency-Key allows clients to safely retry failed requests
            // ES: Extraer IDs de correlación de headers (para rastreo distribuido)
            // ES: Idempotency-Key permite a clientes reintentar solicitudes fallidas de forma segura
            var idempotencyKey = context.Request.Headers["Idempotency-Key"].FirstOrDefault();
            var traceId = context.Request.Headers["X-Trace-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
            var requestId = context.Request.Headers["X-Request-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");

            // EN: Create command from request
            // ES: Crear comando desde la solicitud
            var command = new AllocateDayCommand(
                request.PeriodIdHex,
                request.DeptIdHex,
                request.EmployeeIdHex,
                request.Day,
                idempotencyKey,
                traceId,
                requestId);

            var either = await handler.HandleAsync(command);

            // EN: Pattern match on Either to handle success/error cases
            // ES: Pattern matching en Either para manejar casos de éxito/error
            return either.Match(
                Right: result =>
                {
                    var response = new DayResponse(result.Status, request.Day, result.SlotId);
                    return result.Status switch
                    {
                        "SUCCESS" => Results.Ok(response),
                        "FULL" => Results.Conflict(response),
                        _ => Results.StatusCode(500)
                    };
                },
                Left: error =>
                {
                    var errorMessage = error.Message;

                    // EN: Handle validation errors with BadRequest (400)
                    // ES: Manejar errores de validación con BadRequest (400)
                    if (errorMessage.StartsWith("INVALID_DATE"))
                        return Results.BadRequest(new DayResponse("INVALID_DATE", request.Day));
                    if (errorMessage.StartsWith("INVALID_ID"))
                        return Results.BadRequest(new DayResponse("INVALID_ID", request.Day));

                    // EN: Handle rate limit exceeded with 429 Too Many Requests
                    // ES: Manejar límite de tasa excedido con 429 Too Many Requests
                    if (errorMessage.StartsWith("RATE_LIMIT_EXCEEDED"))
                        return Results.StatusCode(429); // Too Many Requests

                    // EN: Handle circuit breaker open (service unavailable) with 503
                    // ES: Manejar circuit breaker abierto (servicio no disponible) con 503
                    if (errorMessage.StartsWith("SERVICE_UNAVAILABLE"))
                        return Results.StatusCode(503); // Service Unavailable

                    // EN: All other errors return InternalServerError (500)
                    // ES: Todos los otros errores retornan InternalServerError (500)
                    return Results.StatusCode(500);
                }
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing day allocation request for day {Day}", request.Day);
            return Results.StatusCode(500);
        }
    }

    /// <summary>
    /// EN: Handles full week (7 consecutive days) vacation allocation requests
    /// EN: Uses two-phase commit internally to ensure atomic week allocation
    /// EN: Compatible with Node.js API contract
    ///
    /// ES: Maneja solicitudes de asignación de vacaciones de semana completa (7 días consecutivos)
    /// ES: Usa commit en dos fases internamente para asegurar asignación atómica de semana
    /// ES: Compatible con contrato de API de Node.js
    /// </summary>
    private static async Task<IResult> AllocateWeek(
        [FromBody] WeekRequest request,
        ICommandHandler<AllocateWeekCommand, Either<Error, WeekAllocationResult>> handler,
        ILogger<VacationService> logger,
        HttpContext context)
    {
        try
        {
            // EN: Extract correlation IDs for distributed tracing
            // ES: Extraer IDs de correlación para rastreo distribuido
            var traceId = context.Request.Headers["X-Trace-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
            var requestId = context.Request.Headers["X-Request-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");

            // EN: Create command from request
            // ES: Crear comando desde la solicitud
            var command = new AllocateWeekCommand(
                request.PeriodIdHex,
                request.DeptIdHex,
                request.EmployeeIdHex,
                request.StartDay,
                traceId,
                requestId);

            var either = await handler.HandleAsync(command);

            // EN: Pattern match on Either to handle success/error cases
            // ES: Pattern matching en Either para manejar casos de éxito/error
            return either.Match(
                Right: result =>
                {
                    var slots = result.Slots?.Select(s => new DaySlotInfo(s.Day, s.SlotId)).ToList();
                    var response = new WeekResponse(result.Status, request.StartDay, slots);
                    return result.Status switch
                    {
                        "SUCCESS" => Results.Ok(response),
                        "FULL" => Results.Conflict(response),
                        _ => Results.StatusCode(500)
                    };
                },
                Left: error =>
                {
                    var errorMessage = error.Message;

                    // EN: Handle validation errors with BadRequest (400)
                    // ES: Manejar errores de validación con BadRequest (400)
                    if (errorMessage.StartsWith("INVALID_DATE"))
                        return Results.BadRequest(new WeekResponse("INVALID_DATE", request.StartDay));
                    if (errorMessage.StartsWith("INVALID_ID"))
                        return Results.BadRequest(new WeekResponse("INVALID_ID", request.StartDay));

                    // EN: Handle rate limit exceeded with 429 Too Many Requests
                    // ES: Manejar límite de tasa excedido con 429 Too Many Requests
                    if (errorMessage.StartsWith("RATE_LIMIT_EXCEEDED"))
                        return Results.StatusCode(429); // Too Many Requests

                    // EN: Handle circuit breaker open (service unavailable) with 503
                    // ES: Manejar circuit breaker abierto (servicio no disponible) con 503
                    if (errorMessage.StartsWith("SERVICE_UNAVAILABLE"))
                        return Results.StatusCode(503); // Service Unavailable

                    // EN: All other errors return InternalServerError (500)
                    // ES: Todos los otros errores retornan InternalServerError (500)
                    return Results.StatusCode(500);
                }
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing week allocation request");
            return Results.StatusCode(500);
        }
    }

    /// <summary>
    /// EN: Cleanup endpoint to release expired HELD slots back to AVAILABLE
    /// EN: This is a safety mechanism for stuck reservations
    /// EN: Should be called periodically (e.g., via cron job or scheduled task)
    ///
    /// ES: Endpoint de limpieza para liberar slots HELD expirados de vuelta a AVAILABLE
    /// ES: Este es un mecanismo de seguridad para reservas atascadas
    /// ES: Debe ser llamado periódicamente (ej. vía cron job o tarea programada)
    /// </summary>
    private static async Task<IResult> CleanupExpired(
        ICommandHandler<CleanupExpiredSlotsCommand, int> handler,
        ILogger<VacationService> logger)
    {
        try
        {
            var command = new CleanupExpiredSlotsCommand();
            var count = await handler.HandleAsync(command);
            var response = new CleanupResponse(count);

            logger.LogInformation("Cleanup completed: {Count} records removed", count);
            return Results.Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during cleanup operation");
            return Results.Problem(
                detail: "Internal server error during cleanup",
                statusCode: 500);
        }
    }
}
