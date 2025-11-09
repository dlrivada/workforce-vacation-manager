/**
 * EN: Admin HR endpoints for integrity checking and investigation
 * ES: Endpoints de administración HR para verificación de integridad e investigación
 */

using Microsoft.AspNetCore.Mvc;
using VacationApi.CQRS;
using VacationApi.CQRS.Queries;
using VacationApi.Mappers;
using VacationApi.Models;
using VacationApi.Hypermedia;
using LanguageExt;
using static LanguageExt.Prelude;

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

    private static Task<IResult> GetDayAllocations(
        [AsParameters] DayAllocationsRequest request,
        IQueryHandler<GetDayAllocationsQuery, DayAllocationsResult> handler,
        VacationLinkGenerator linkGenerator,
        HttpContext context)
    {
        var validated = ValidateDayAllocations(request);

        return validated.Match(
            Left: error => Task.FromResult(Results.BadRequest(error)),
            Right: query => Execute(
                () => query,
                handler,
                result =>
                {
                    var response = result.ToResponse();

                    // Content negotiation: check if client accepts HATEOAS
                    var acceptHeader = context.Request.Headers.Accept.ToString();
                    var wantsHateoas = acceptHeader.Contains("application/hal+json", StringComparison.OrdinalIgnoreCase) ||
                                       acceptHeader.Contains("application/vnd.api+json", StringComparison.OrdinalIgnoreCase);

                    if (wantsHateoas)
                    {
                        var hateoasResponse = response.ToHypermedia(linkGenerator);
                        return Results.Ok(hateoasResponse);
                    }

                    // Return standard version (backward compatible)
                    return Results.Ok(response);
                },
                errorCode: "DAY_ALLOCATIONS_FAILED"));
    }

    private static Task<IResult> CheckDuplicates(
        [AsParameters] CheckDuplicatesRequest request,
        IQueryHandler<CheckDuplicatesQuery, DuplicatesResult> handler)
    {
        return Execute(
            () => new CheckDuplicatesQuery(request.DeptIdHex),
            handler,
            result => Results.Ok(result.ToResponse()),
            errorCode: "CHECK_DUPLICATES_FAILED");
    }

    private static Task<IResult> GetAuditTrail(
        IQueryHandler<GetAuditTrailQuery, AuditTrailResult> handler,
        [AsParameters] AuditTrailRequest request)
    {
        return Execute(
            () => new GetAuditTrailQuery(request.CorrelationId, request.Day, request.Limit == 0 ? 50 : request.Limit),
            handler,
            result => Results.Ok(result.ToResponse()),
            errorCode: "AUDIT_TRAIL_FAILED");
    }

    private static Task<IResult> CheckConstraints(
        [AsParameters] CheckConstraintsRequest request,
        IQueryHandler<CheckConstraintsQuery, ConstraintsResult> handler)
    {
        return Execute(
            () => new CheckConstraintsQuery(request.DeptIdHex),
            handler,
            result => Results.Ok(result.ToResponse()),
            errorCode: "CONSTRAINTS_CHECK_FAILED");
    }

    private static Task<IResult> GetSystemStats(
        IQueryHandler<GetSystemStatsQuery, SystemStatsResult> handler,
        VacationLinkGenerator linkGenerator,
        HttpContext context)
    {
        return Execute(
            () => new GetSystemStatsQuery(),
            handler,
            result =>
            {
                var response = result.ToResponse();

                // Content negotiation: check if client accepts HATEOAS
                var acceptHeader = context.Request.Headers.Accept.ToString();
                var wantsHateoas = acceptHeader.Contains("application/hal+json", StringComparison.OrdinalIgnoreCase) ||
                                   acceptHeader.Contains("application/vnd.api+json", StringComparison.OrdinalIgnoreCase);

                if (wantsHateoas)
                {
                    var hateoasResponse = response.ToHypermedia(linkGenerator);
                    return Results.Ok(hateoasResponse);
                }

                // Return standard version (backward compatible)
                return Results.Ok(response);
            },
            errorCode: "SYSTEM_STATS_FAILED");
    }

    private static Either<ErrorResponse, GetDayAllocationsQuery> ValidateDayAllocations(DayAllocationsRequest request) =>
        from day in Optional(request.Day).Filter(NotEmpty)
            .ToEither(() => MissingParameters())
        from dept in Optional(request.DeptIdHex).Filter(NotEmpty)
            .ToEither(() => MissingParameters())
        select new GetDayAllocationsQuery(day, dept);

    private static Task<IResult> Execute<TQuery, TResult>(
        Func<TQuery> buildQuery,
        IQueryHandler<TQuery, TResult> handler,
        Func<TResult, IResult> onSuccess,
        string errorCode)
        where TQuery : IQuery<TResult>
    {
        var flow = TryAsync(async () =>
        {
            var result = await handler.HandleAsync(buildQuery());
            return onSuccess(result);
        });

        return flow.Match(identity, ex => Failure(errorCode, ex));
    }

    private static IResult Failure(string code, Exception ex) =>
        Results.Json(new ErrorResponse(code, ex.Message), statusCode: 500);

    private static ErrorResponse MissingParameters() =>
        new("MISSING_PARAMETERS", "day and deptIdHex query parameters are required.");

    private static bool NotEmpty(string value) => !string.IsNullOrWhiteSpace(value);
}
