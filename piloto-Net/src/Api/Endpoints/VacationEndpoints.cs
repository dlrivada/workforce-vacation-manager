using Microsoft.AspNetCore.Mvc;
using System.Linq;
using VacationApi.Mappers;
using VacationApi.Models;
using VacationApi.Services;
using VacationApi.CQRS;
using VacationApi.CQRS.Commands;
using VacationApi.Hypermedia;
using LanguageExt;
using LanguageExt.Common;
using static LanguageExt.Prelude;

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
    private static Task<IResult> AllocateDay(
        [FromBody] DayRequest request,
        ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>> handler,
        ILogger<VacationService> logger,
        HttpContext context,
        VacationLinkGenerator linkGenerator)
    {
        var flow =
            TryAsync(async () =>
            {
                var command = request.ToAllocateDayCommand(context.ToAllocationHeaders());
                return await handler.HandleAsync(command);
            })
            .Map(ToResult);

        return flow.Match(identity, OnException);

        IResult ToResult(Either<Error, AllocationResult> either) =>
            either
                .Map(DaySuccess)
                .MapLeft(error => error.ToDayErrorMapping().ToResult())
                .Match(identity, identity);

        IResult DaySuccess(AllocationResult result)
        {
            var response = result.ToDayResponse(request);

            // Content negotiation: check if client accepts HATEOAS (application/hal+json or application/vnd.api+json)
            var acceptHeader = context.Request.Headers.Accept.ToString();
            var wantsHateoas = acceptHeader.Contains("application/hal+json", StringComparison.OrdinalIgnoreCase) ||
                               acceptHeader.Contains("application/vnd.api+json", StringComparison.OrdinalIgnoreCase);

            if (wantsHateoas)
            {
                var hateoasResponse = response.ToHypermedia(linkGenerator, request.DeptIdHex);
                return result.Status switch
                {
                    "SUCCESS" => Results.Ok(hateoasResponse),
                    "FULL" => Results.Conflict(hateoasResponse),
                    _ => Results.Json(new ErrorResponse("DAY_ALLOCATION_UNKNOWN_STATUS", "Allocation finished with an unexpected status."), statusCode: 500)
                };
            }

            // Return standard version (backward compatible - default for application/json)
            return result.Status switch
            {
                "SUCCESS" => Results.Ok(response),
                // EN: 409 Conflict is a published contract for FULL responses; do not change without updating docs
                // ES: 409 Conflict es parte del contrato público para respuestas FULL; no cambiar sin actualizar docs
                "FULL" => Results.Conflict(response),
                _ => Results.Json(new ErrorResponse("DAY_ALLOCATION_UNKNOWN_STATUS", "Allocation finished with an unexpected status."), statusCode: 500)
            };
        }

        IResult OnException(Exception ex)
        {
            logger.LogError(ex, "Error processing day allocation request for day {Day}", request.Day);
            return Results.Json(new ErrorResponse("DAY_ALLOCATION_EXCEPTION", "Unexpected server error processing day allocation."), statusCode: 500);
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
    private static Task<IResult> AllocateWeek(
        [FromBody] WeekRequest request,
        ICommandHandler<AllocateWeekCommand, Either<Error, WeekAllocationResult>> handler,
        ILogger<VacationService> logger,
        HttpContext context,
        VacationLinkGenerator linkGenerator)
    {
        var flow =
            TryAsync(async () =>
            {
                var command = request.ToAllocateWeekCommand(context.ToAllocationHeaders());
                return await handler.HandleAsync(command);
            })
            .Map(ToResult);

        return flow.Match(identity, OnException);

        IResult ToResult(Either<Error, WeekAllocationResult> either) =>
            either
                .Map(WeekSuccess)
                .MapLeft(error => error.ToWeekErrorMapping().ToResult())
                .Match(identity, identity);

        IResult WeekSuccess(WeekAllocationResult result)
        {
            var response = result.ToWeekResponse(request);

            // Content negotiation: check if client accepts HATEOAS
            var acceptHeader = context.Request.Headers.Accept.ToString();
            var wantsHateoas = acceptHeader.Contains("application/hal+json", StringComparison.OrdinalIgnoreCase) ||
                               acceptHeader.Contains("application/vnd.api+json", StringComparison.OrdinalIgnoreCase);

            if (wantsHateoas)
            {
                var hateoasResponse = response.ToHypermedia(linkGenerator, request.DeptIdHex);
                return result.Status switch
                {
                    "SUCCESS" => Results.Ok(hateoasResponse),
                    "FULL" => Results.Conflict(hateoasResponse),
                    _ => Results.Json(new ErrorResponse("WEEK_ALLOCATION_UNKNOWN_STATUS", "Allocation finished with an unexpected status."), statusCode: 500)
                };
            }

            // Return standard version (backward compatible)
            return result.Status switch
            {
                "SUCCESS" => Results.Ok(response),
                // EN: 409 Conflict is a published contract for FULL responses; do not change without updating docs
                // ES: 409 Conflict es parte del contrato público para respuestas FULL; no cambiar sin actualizar docs
                "FULL" => Results.Conflict(response),
                _ => Results.Json(new ErrorResponse("WEEK_ALLOCATION_UNKNOWN_STATUS", "Allocation finished with an unexpected status."), statusCode: 500)
            };
        }

        IResult OnException(Exception ex)
        {
            logger.LogError(ex, "Error processing week allocation request");
            return Results.Json(new ErrorResponse("WEEK_ALLOCATION_EXCEPTION", "Unexpected server error processing week allocation."), statusCode: 500);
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
    private static Task<IResult> CleanupExpired(
        ICommandHandler<CleanupExpiredSlotsCommand, int> handler,
        ILogger<VacationService> logger)
    {
        var flow =
            TryAsync(async () => await handler.HandleAsync(new CleanupExpiredSlotsCommand()))
                .Map(CleanupSuccess);

        return flow.Match(identity, OnException);

        IResult CleanupSuccess(int count)
        {
            logger.LogInformation("Cleanup completed: {Count} records removed", count);
            return Results.Ok(count.ToCleanupResponse());
        }

        IResult OnException(Exception ex)
        {
            logger.LogError(ex, "Error during cleanup operation");
            return Results.Json(new ErrorResponse("CLEANUP_FAILED", "Internal server error during cleanup."), statusCode: 500);
        }
    }

    private static IResult ToResult(this ErrorMapping mapping) =>
        Results.Json(mapping.Payload, statusCode: mapping.StatusCode);
}
