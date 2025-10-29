using Npgsql;
using System.Text.Json;
using VacationApi.CQRS.Queries;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for GetAuditTrailQuery - reads directly from database
/// </summary>
public class GetAuditTrailQueryHandler(IConfiguration configuration)
    : IQueryHandler<GetAuditTrailQuery, AuditTrailResult>
{
    public async Task<AuditTrailResult> HandleAsync(GetAuditTrailQuery query)
    {
        var limit = query.Limit;
        if (limit <= 0) limit = 50;
        if (limit > 500) limit = 500;

        var connectionString = configuration.GetConnectionString("PostgreSQL") ??
            "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var sql = "SELECT trace_id, request_id, type, data, created_at FROM audit_events WHERE 1=1";
        var parameters = new List<(string name, object value)>();

        if (!string.IsNullOrEmpty(query.CorrelationId))
        {
            sql += " AND trace_id = @traceId";
            parameters.Add(("traceId", query.CorrelationId));
        }

        if (!string.IsNullOrEmpty(query.Day))
        {
            sql += " AND day = @day";
            parameters.Add(("day", query.Day));
        }

        sql += " ORDER BY created_at DESC LIMIT @limit";
        parameters.Add(("limit", limit));

        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in parameters)
        {
            cmd.Parameters.AddWithValue(name, value);
        }

        var events = new List<AuditEvent>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var dataJson = reader.GetString(3);
            var data = JsonSerializer.Deserialize<JsonElement>(dataJson);

            events.Add(new AuditEvent(
                TraceId: reader.GetString(0),
                RequestId: reader.GetString(1),
                EventType: reader.GetString(2),
                Data: data,
                CreatedAt: reader.GetDateTime(4)
            ));
        }

        return new AuditTrailResult(events.Count, events);
    }
}
