using Microsoft.AspNetCore.Mvc;
using Npgsql;
using VacationApi.Models;
using LanguageExt;
using static LanguageExt.Prelude;

namespace VacationApi.Endpoints;

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/admin/bootstrap", Bootstrap)
            .WithName("Bootstrap")
            .WithTags("Admin")
            .Produces(200)
            .Produces(500);
    }

    private static Task<IResult> Bootstrap(
        [FromServices] IConfiguration configuration,
        [FromServices] ILogger<Program> logger)
    {
        var flow = TryAsync(async () =>
        {
            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                @"UPDATE day_slots SET employee_id = NULL, status = 'AVAILABLE' WHERE status = 'ALLOCATED';
                  DELETE FROM idempotency_keys;
                  DELETE FROM audit_events WHERE type IN ('REQUEST_DAY', 'REQUEST_WEEK');",
                conn);

            var rowsDeleted = await cmd.ExecuteNonQueryAsync();

            logger.LogInformation("Bootstrap completed: cleared allocated requests and related data");

            return Results.Ok(new BootstrapResponse(true, rowsDeleted, "Database reset for testing")) as IResult;
        });

        return flow.Match(identity, OnException);

        IResult OnException(Exception ex)
        {
            logger.LogError(ex, "Error during bootstrap");
            return Results.Json(new ErrorResponse("BOOTSTRAP_FAILED", ex.Message), statusCode: 500);
        }
    }
}
