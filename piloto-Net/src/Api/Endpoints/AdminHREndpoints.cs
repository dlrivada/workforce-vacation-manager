/**
 * EN: Admin HR endpoints for integrity checking and investigation
 * ES: Endpoints de administración HR para verificación de integridad e investigación
 */

using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Text.Json;
using VacationApi.CQRS;
using VacationApi.CQRS.Queries;

namespace VacationApi.Endpoints;

public static class AdminHREndpoints
{
    public static void MapAdminHREndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/admin").WithTags("Admin");

        group.MapGet("/day-allocations", GetDayAllocations)
            .WithName("GetDayAllocations")
            .Produces(200)
            .Produces(400);

        group.MapGet("/check-duplicates", CheckDuplicates)
            .WithName("CheckDuplicates")
            .Produces(200);

        group.MapGet("/audit-trail", GetAuditTrail)
            .WithName("GetAuditTrail")
            .Produces(200);

        group.MapGet("/check-constraints", CheckConstraints)
            .WithName("CheckConstraints")
            .Produces(200);

        group.MapGet("/stats", GetSystemStats)
            .WithName("GetSystemStats")
            .Produces(200);
    }

    private static async Task<IResult> GetDayAllocations(
        [FromQuery] string? day,
        [FromQuery] string? deptIdHex,
        IQueryHandler<GetDayAllocationsQuery, DayAllocationsResult> handler)
    {
        if (string.IsNullOrEmpty(day) || string.IsNullOrEmpty(deptIdHex))
        {
            return Results.BadRequest(new { error = "Missing day or deptIdHex parameter" });
        }

        try
        {
            var query = new GetDayAllocationsQuery(day, deptIdHex);
            var result = await handler.HandleAsync(query);

            return Results.Ok(new
            {
                day = result.Day,
                deptIdHex = result.DeptIdHex,
                count = result.Count,
                maxSlots = result.MaxSlots,
                slots = result.Slots.Select(s => new
                {
                    slotNo = s.SlotNo,
                    employeeId = s.EmployeeId,
                    status = s.Status
                })
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> CheckDuplicates(
        [FromQuery] string? deptIdHex,
        IQueryHandler<CheckDuplicatesQuery, DuplicatesResult> handler)
    {
        try
        {
            var query = new CheckDuplicatesQuery(deptIdHex);
            var result = await handler.HandleAsync(query);

            return Results.Ok(new
            {
                duplicatesFound = result.DuplicatesFound,
                duplicates = result.Duplicates.Select(d => new
                {
                    employeeId = d.EmployeeId,
                    day = d.Day,
                    count = d.Count
                })
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> GetAuditTrail(
        IQueryHandler<GetAuditTrailQuery, AuditTrailResult> handler,
        [FromQuery] string? correlationId = null,
        [FromQuery] string? day = null,
        [FromQuery] int limit = 50)
    {
        try
        {
            var query = new GetAuditTrailQuery(correlationId, day, limit == 0 ? 50 : limit);
            var result = await handler.HandleAsync(query);

            return Results.Ok(new
            {
                count = result.Count,
                events = result.Events.Select(e => new
                {
                    traceId = e.TraceId,
                    requestId = e.RequestId,
                    eventType = e.EventType,
                    data = e.Data,
                    createdAt = e.CreatedAt
                })
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> CheckConstraints(
        [FromQuery] string? deptIdHex,
        IQueryHandler<CheckConstraintsQuery, ConstraintsResult> handler)
    {
        try
        {
            var query = new CheckConstraintsQuery(deptIdHex);
            var result = await handler.HandleAsync(query);

            return Results.Ok(new
            {
                violationsFound = result.ViolationsFound,
                violations = result.Violations.Select(v => new
                {
                    day = v.Day,
                    allocated = v.Allocated,
                    max = v.Max,
                    excess = v.Excess
                })
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> GetSystemStats(
        IQueryHandler<GetSystemStatsQuery, SystemStatsResult> handler)
    {
        try
        {
            var query = new GetSystemStatsQuery();
            var result = await handler.HandleAsync(query);

            return Results.Ok(new
            {
                slots = new
                {
                    total = result.Slots.Total,
                    allocated = result.Slots.Allocated,
                    available = result.Slots.Available,
                    utilizationPercent = result.Slots.UtilizationPercent
                },
                audit = new
                {
                    totalEvents = result.Audit.TotalEvents
                }
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }
}
