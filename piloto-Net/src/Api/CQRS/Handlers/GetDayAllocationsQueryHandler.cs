using Npgsql;
using VacationApi.CQRS.Queries;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for GetDayAllocationsQuery - reads directly from database
/// </summary>
public class GetDayAllocationsQueryHandler(IConfiguration configuration)
    : IQueryHandler<GetDayAllocationsQuery, DayAllocationsResult>
{
    public async Task<DayAllocationsResult> HandleAsync(GetDayAllocationsQuery query)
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

        cmd.Parameters.AddWithValue("day", query.Day);
        cmd.Parameters.AddWithValue("deptIdHex", query.DeptIdHex);

        var slots = new List<SlotAllocation>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            slots.Add(new SlotAllocation(
                SlotNo: reader.GetInt32(0),
                EmployeeId: reader.IsDBNull(1) ? null : reader.GetString(1),
                Status: reader.GetString(2)
            ));
        }

        return new DayAllocationsResult(
            query.Day,
            query.DeptIdHex,
            slots.Count,
            3,
            slots
        );
    }
}
