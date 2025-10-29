using Npgsql;
using VacationApi.CQRS.Queries;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for CheckDuplicatesQuery - reads directly from database
/// </summary>
public class CheckDuplicatesQueryHandler(IConfiguration configuration)
    : IQueryHandler<CheckDuplicatesQuery, DuplicatesResult>
{
    public async Task<DuplicatesResult> HandleAsync(CheckDuplicatesQuery query)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQL") ??
            "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var sql = @"SELECT employee_id, day, COUNT(*) as count
                   FROM day_slots
                   WHERE status = 'ALLOCATED' AND employee_id IS NOT NULL";

        if (!string.IsNullOrEmpty(query.DeptIdHex))
        {
            sql += " AND dept_id = @deptIdHex";
        }

        sql += @" GROUP BY employee_id, day
                 HAVING COUNT(*) > 1";

        await using var cmd = new NpgsqlCommand(sql, conn);

        if (!string.IsNullOrEmpty(query.DeptIdHex))
        {
            cmd.Parameters.AddWithValue("deptIdHex", query.DeptIdHex);
        }

        var duplicates = new List<DuplicateAllocation>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            duplicates.Add(new DuplicateAllocation(
                EmployeeId: reader.GetString(0),
                Day: reader.GetString(1),
                Count: Convert.ToInt32(reader.GetInt64(2))
            ));
        }

        return new DuplicatesResult(duplicates.Count, duplicates);
    }
}
