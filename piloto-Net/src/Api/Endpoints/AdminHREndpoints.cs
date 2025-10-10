/**
 * EN: Admin HR endpoints for integrity checking and investigation
 * ES: Endpoints de administración HR para verificación de integridad e investigación
 */

using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Text.Json;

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
        [FromServices] IConfiguration configuration)
    {
        if (string.IsNullOrEmpty(day) || string.IsNullOrEmpty(deptIdHex))
        {
            return Results.BadRequest(new { error = "Missing day or deptIdHex parameter" });
        }

        try
        {
            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                @"SELECT slot_no, employee_id, status
                  FROM day_slots
                  WHERE day = @day AND dept_id = @deptIdHex AND status = 'ALLOCATED'
                  ORDER BY slot_no ASC",
                conn);

            cmd.Parameters.AddWithValue("day", day);
            cmd.Parameters.AddWithValue("deptIdHex", deptIdHex);

            var slots = new List<object>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                slots.Add(new
                {
                    slotNo = reader.GetInt32(0),
                    employeeId = reader.IsDBNull(1) ? null : reader.GetString(1),
                    status = reader.GetString(2)
                });
            }

            return Results.Ok(new
            {
                day,
                deptIdHex,
                count = slots.Count,
                maxSlots = 3,
                slots
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> CheckDuplicates(
        [FromQuery] string? deptIdHex,
        [FromServices] IConfiguration configuration)
    {
        try
        {
            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            var sql = @"SELECT employee_id, day, COUNT(*) as count
                       FROM day_slots
                       WHERE status = 'ALLOCATED' AND employee_id IS NOT NULL";

            if (!string.IsNullOrEmpty(deptIdHex))
            {
                sql += " AND dept_id = @deptIdHex";
            }

            sql += @" GROUP BY employee_id, day
                     HAVING COUNT(*) > 1";

            await using var cmd = new NpgsqlCommand(sql, conn);

            if (!string.IsNullOrEmpty(deptIdHex))
            {
                cmd.Parameters.AddWithValue("deptIdHex", deptIdHex);
            }

            var duplicates = new List<object>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                duplicates.Add(new
                {
                    employeeId = reader.GetString(0),
                    day = reader.GetString(1),
                    count = Convert.ToInt32(reader.GetInt64(2))
                });
            }

            return Results.Ok(new
            {
                duplicatesFound = duplicates.Count,
                duplicates
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> GetAuditTrail(
        [FromQuery] string? correlationId,
        [FromQuery] string? day,
        [FromQuery] int limit = 50,
        [FromServices] IConfiguration configuration = null!)
    {
        try
        {
            if (limit <= 0) limit = 50;
            if (limit > 500) limit = 500;

            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            var sql = "SELECT trace_id, request_id, type, data, created_at FROM audit_events WHERE 1=1";
            var parameters = new List<(string name, object value)>();

            if (!string.IsNullOrEmpty(correlationId))
            {
                sql += " AND trace_id = @traceId";
                parameters.Add(("traceId", correlationId));
            }

            if (!string.IsNullOrEmpty(day))
            {
                sql += " AND day = @day";
                parameters.Add(("day", day));
            }

            sql += " ORDER BY created_at DESC LIMIT @limit";
            parameters.Add(("limit", limit));

            await using var cmd = new NpgsqlCommand(sql, conn);
            foreach (var (name, value) in parameters)
            {
                cmd.Parameters.AddWithValue(name, value);
            }

            var events = new List<object>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var dataJson = reader.GetString(3);
                var data = JsonSerializer.Deserialize<JsonElement>(dataJson);

                events.Add(new
                {
                    traceId = reader.GetString(0),
                    requestId = reader.GetString(1),
                    eventType = reader.GetString(2),
                    data,
                    createdAt = reader.GetDateTime(4)
                });
            }

            return Results.Ok(new
            {
                count = events.Count,
                events
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> CheckConstraints(
        [FromQuery] string? deptIdHex,
        [FromServices] IConfiguration configuration)
    {
        try
        {
            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            var sql = @"SELECT day, COUNT(*) as count
                       FROM day_slots
                       WHERE status = 'ALLOCATED'";

            if (!string.IsNullOrEmpty(deptIdHex))
            {
                sql += " AND dept_id = @deptIdHex";
            }

            sql += @" GROUP BY day, dept_id
                     HAVING COUNT(*) > 3";

            await using var cmd = new NpgsqlCommand(sql, conn);

            if (!string.IsNullOrEmpty(deptIdHex))
            {
                cmd.Parameters.AddWithValue("deptIdHex", deptIdHex);
            }

            var violations = new List<object>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var count = Convert.ToInt32(reader.GetInt64(1));
                violations.Add(new
                {
                    day = reader.GetString(0),
                    allocated = count,
                    max = 3,
                    excess = count - 3
                });
            }

            return Results.Ok(new
            {
                violationsFound = violations.Count,
                violations
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }

    private static async Task<IResult> GetSystemStats([FromServices] IConfiguration configuration)
    {
        try
        {
            var connectionString = configuration.GetConnectionString("PostgreSQL") ??
                "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

            await using var conn = new NpgsqlConnection(connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                @"SELECT
                    (SELECT COUNT(*) FROM day_slots) as total_slots,
                    (SELECT COUNT(*) FROM day_slots WHERE status = 'ALLOCATED') as allocated_slots,
                    (SELECT COUNT(*) FROM day_slots WHERE status = 'AVAILABLE') as available_slots,
                    (SELECT COUNT(*) FROM audit_events) as total_events",
                conn);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var totalSlots = reader.GetInt32(0);
                var allocatedSlots = reader.GetInt32(1);
                var availableSlots = reader.GetInt32(2);
                var totalEvents = reader.GetInt32(3);

                var utilizationPercent = totalSlots > 0
                    ? Math.Round((double)allocatedSlots / totalSlots * 100, 2)
                    : 0;

                return Results.Ok(new
                {
                    slots = new
                    {
                        total = totalSlots,
                        allocated = allocatedSlots,
                        available = availableSlots,
                        utilizationPercent
                    },
                    audit = new
                    {
                        totalEvents = totalEvents
                    }
                });
            }

            return Results.Problem("Failed to retrieve stats", statusCode: 500);
        }
        catch (Exception ex)
        {
            return Results.Problem(detail: ex.Message, statusCode: 500);
        }
    }
}
