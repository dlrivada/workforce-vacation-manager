using Npgsql;
using VacationApi.CQRS.Queries;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for GetSystemStatsQuery - reads directly from database
/// </summary>
public class GetSystemStatsQueryHandler(IConfiguration configuration)
    : IQueryHandler<GetSystemStatsQuery, SystemStatsResult>
{
    public async Task<SystemStatsResult> HandleAsync(GetSystemStatsQuery query)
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

            return new SystemStatsResult(
                new SlotStats(totalSlots, allocatedSlots, availableSlots, utilizationPercent),
                new AuditStats(totalEvents)
            );
        }

        throw new InvalidOperationException("Failed to retrieve system stats");
    }
}
