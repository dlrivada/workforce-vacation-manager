using Npgsql;
using VacationApi.CQRS.Queries;

namespace VacationApi.CQRS.Handlers;

/// <summary>
/// Handler for CheckConstraintsQuery - reads directly from database
/// </summary>
public class CheckConstraintsQueryHandler(IConfiguration configuration)
    : IQueryHandler<CheckConstraintsQuery, ConstraintsResult>
{
    public async Task<ConstraintsResult> HandleAsync(CheckConstraintsQuery query)
    {
        var connectionString = configuration.GetConnectionString("PostgreSQL") ??
            "Host=localhost;Database=vacations;Username=app;Password=app;Maximum Pool Size=100;Minimum Pool Size=10";

        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var sql = @"SELECT day, COUNT(*) as count
                   FROM day_slots
                   WHERE status = 'ALLOCATED'";

        if (!string.IsNullOrEmpty(query.DeptIdHex))
        {
            sql += " AND dept_id = @deptIdHex";
        }

        sql += @" GROUP BY day, dept_id
                 HAVING COUNT(*) > 3";

        await using var cmd = new NpgsqlCommand(sql, conn);

        if (!string.IsNullOrEmpty(query.DeptIdHex))
        {
            cmd.Parameters.AddWithValue("deptIdHex", query.DeptIdHex);
        }

        var violations = new List<ConstraintViolation>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var count = Convert.ToInt32(reader.GetInt64(1));
            violations.Add(new ConstraintViolation(
                Day: reader.GetString(0),
                Allocated: count,
                Max: 3,
                Excess: count - 3
            ));
        }

        return new ConstraintsResult(violations.Count, violations);
    }
}
