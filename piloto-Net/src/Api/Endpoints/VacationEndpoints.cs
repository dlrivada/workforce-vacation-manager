using Microsoft.AspNetCore.Mvc;
using VacationApi.Models;
using VacationApi.Services;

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
        VacationService service,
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

            var result = await service.AllocateDayAsync(request, idempotencyKey, traceId, requestId);

            // EN: Build response matching Node.js API format
            // ES: Construir respuesta coincidiendo con formato de API de Node.js
            var response = new DayResponse(result.Status, request.Day, result.SlotId);

            // EN: Return appropriate HTTP status code based on business result
            // EN: 200 OK = successful allocation
            // EN: 409 Conflict = no slots available (matches Node.js)
            // EN: 400 Bad Request = invalid input
            // ES: Retornar código de estado HTTP apropiado basado en resultado de negocio
            // ES: 200 OK = asignación exitosa
            // ES: 409 Conflict = no hay slots disponibles (coincide con Node.js)
            // ES: 400 Bad Request = entrada inválida
            return result.Status switch
            {
                "SUCCESS" => Results.Ok(response),
                "FULL" => Results.Conflict(response),
                "INVALID_DATE" => Results.BadRequest(new DayResponse("INVALID_DATE", request.Day)),
                "INVALID_ID" => Results.BadRequest(new DayResponse("INVALID_ID", request.Day)),
                _ => Results.StatusCode(500)
            };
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
        VacationService service,
        ILogger<VacationService> logger,
        HttpContext context)
    {
        try
        {
            // EN: Extract correlation IDs for distributed tracing
            // ES: Extraer IDs de correlación para rastreo distribuido
            var traceId = context.Request.Headers["X-Trace-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
            var requestId = context.Request.Headers["X-Request-ID"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");

            var result = await service.AllocateWeekAsync(request, traceId, requestId);

            // EN: Transform internal result to API response format
            // ES: Transformar resultado interno a formato de respuesta de API
            var slots = result.Slots?.Select(s => new DaySlotInfo(s.Day, s.SlotId)).ToList();
            var response = new WeekResponse(result.Status, request.StartDay, slots);

            // EN: Return status matching Node.js API behavior
            // ES: Retornar estado coincidiendo con comportamiento de API de Node.js
            return result.Status switch
            {
                "SUCCESS" => Results.Ok(response),
                "FULL" => Results.Conflict(response),
                "INVALID_DATE" => Results.BadRequest(new WeekResponse("INVALID_DATE", request.StartDay)),
                "INVALID_ID" => Results.BadRequest(new WeekResponse("INVALID_ID", request.StartDay)),
                _ => Results.StatusCode(500)
            };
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
        VacationService service,
        ILogger<VacationService> logger)
    {
        try
        {
            var count = await service.CleanupExpiredAsync();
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
