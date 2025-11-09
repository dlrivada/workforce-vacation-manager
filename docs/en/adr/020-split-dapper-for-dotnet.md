# ADR-020: Dapper Micro-ORM for piloto-Net

**Status:** Accepted

**Date:** 2025-01-12

**Deciders:** Tech Lead, .NET Team Lead, Performance Engineer

**Technical Story:** Selecting data access layer for piloto-Net with performance as top priority

---

## Context

The piloto-Net implementation (.NET 9 + PostgreSQL) needs a data access layer to:

- Execute SQL queries and map results to C# objects
- Provide type-safe query parameters
- Handle transactions and pessimistic locking
- Achieve maximum performance (<5ms query latency at p95)
- Maintain full control over generated SQL

Forces at play:

- **Performance requirements**: Target <5ms query latency (vs ~20ms with EF Core)
- **Control**: Need explicit control over SQL for optimization
- **Simplicity**: Avoid ORM complexity (lazy loading, change tracking, N+1 queries)
- **Type safety**: C# compiler should catch mapping errors
- **Team preferences**: .NET team prefers SQL-first approach
- **No migrations**: Willing to manage schema manually for better control

---

## Decision

Use Dapper 2.1+ as the micro-ORM specifically for piloto-Net:

**Key Characteristics:**

- **Micro-ORM**: Minimal abstraction over ADO.NET
- **Write SQL, get objects**: Developer writes raw SQL, Dapper maps to C# POCOs
- **No migrations framework**: Schema managed manually (embedded in DatabaseInitializer.cs)
- **No change tracking**: Explicit UPDATE statements required
- **Performance**: ~1ms query latency (same as raw ADO.NET)

**Core Features:**

1. **Simple Mapping**: SQL to POCO

   ```csharp
   const string sql = "SELECT * FROM day_slots WHERE day = @Day AND dept_id_hex = @DeptIdHex";
   var slots = await connection.QueryAsync<DaySlot>(sql, new { Day = day, DeptIdHex = deptIdHex });
   ```

2. **Parameterized Queries**: Automatic SQL injection prevention

   ```csharp
   var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(
     "SELECT * FROM day_slots WHERE id = @Id",
     new { Id = slotId }
   );
   ```

3. **Transactions**: Explicit transaction control

   ```csharp
   await using var connection = new NpgsqlConnection(_connectionString);
   await connection.OpenAsync();
   await using var transaction = await connection.BeginTransactionAsync();
   try {
     await connection.ExecuteAsync(insertSql, param, transaction);
     await connection.ExecuteAsync(updateSql, param, transaction);
     await transaction.CommitAsync();
   } catch {
     await transaction.RollbackAsync();
     throw;
   }
   ```

4. **Multi-mapping**: JOIN queries to multiple objects

   ```csharp
   const string sql = @"
     SELECT s.*, a.* FROM day_slots s
     INNER JOIN audit_events a ON s.id = a.slot_id
     WHERE s.day = @Day";

   var results = await connection.QueryAsync<DaySlot, AuditEvent, (DaySlot, AuditEvent)>(
     sql,
     (slot, audit) => (slot, audit),
     new { Day = day }
   );
   ```

5. **Bulk Operations**: Execute multiple statements efficiently

   ```csharp
   const string sql = "INSERT INTO day_slots (day, dept_id_hex, slot_index) VALUES (@Day, @DeptIdHex, @SlotIndex)";
   await connection.ExecuteAsync(sql, slotsToInsert); // Batched automatically
   ```

**Schema Management Approach:**

- **No migration framework**: Schema defined in `src/Api/Data/DatabaseInitializer.cs`
- **Idempotent SQL**: Use `CREATE TABLE IF NOT EXISTS`, `CREATE INDEX IF NOT EXISTS`
- **Run at startup**: Tables and indexes created automatically if missing
- **Version control**: Schema changes tracked via git commits

```csharp
// src/Api/Data/DatabaseInitializer.cs
public static async Task InitializeSchemaAsync(string connectionString)
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string createTablesSql = @"
      CREATE TABLE IF NOT EXISTS day_slots (
        id SERIAL PRIMARY KEY,
        day DATE NOT NULL,
        dept_id_hex VARCHAR(32) NOT NULL,
        slot_index INT NOT NULL,
        allocated BOOLEAN DEFAULT FALSE,
        employee_id VARCHAR(32),
        created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
      );

      CREATE INDEX IF NOT EXISTS idx_day_dept
        ON day_slots(day, dept_id_hex);

      CREATE INDEX IF NOT EXISTS idx_allocated
        ON day_slots(day, dept_id_hex)
        WHERE NOT allocated;
    ";

    await connection.ExecuteAsync(createTablesSql);
}
```

---

## Consequences

### Positive Consequences

- **Excellent performance**: ~1ms query latency (vs ~20ms with EF Core)
- **Full SQL control**: Optimize every query for performance
- **Simplicity**: No ORM magic, no hidden queries, no surprises
- **Lightweight**: Dapper is ~150KB (vs EF Core's ~10MB)
- **Easy debugging**: See exact SQL being executed
- **No N+1 queries**: All queries are explicit
- **Type safety**: Compiler checks parameter types and POCO mapping

### Negative Consequences

- **Manual SQL**: More typing than ORM (write INSERT/UPDATE statements explicitly)
- **No migrations framework**: Schema changes require manual SQL in DatabaseInitializer.cs
- **No relationship tracking**: Must manually JOIN related tables
- **Schema drift risk**: Database and POCOs can get out of sync (mitigated by integration tests)
- **Repetitive CRUD**: No automatic CRUD generation (acceptable trade-off)

### Neutral Consequences

- **String-based SQL**: SQL in strings (not type-checked), but parameters are type-safe
- **Learning curve**: Developers need to write good SQL (team has SQL skills)

---

## Alternatives Considered

### Alternative 1: Entity Framework Core 9

**Pros:**

- Full-featured ORM with migrations, change tracking, LINQ queries
- Excellent tooling (migrations, scaffolding, debugger visualizers)
- Official Microsoft support
- Industry standard for .NET

**Cons:**

- ~20ms overhead per query (vs ~1ms for Dapper)
- Complex abstraction (lazy loading, N+1 queries, change tracking overhead)
- Large bundle size (~10MB vs 150KB)
- Can generate suboptimal SQL

**Why rejected for piloto-Net:** Performance is top priority; EF Core overhead not acceptable. Used in many production apps, but not here.

### Alternative 2: NHibernate

**Pros:**

- Mature ORM with advanced features
- Good PostgreSQL support
- Powerful query language (HQL)

**Cons:**

- Even more complex than EF Core
- Steeper learning curve
- Less .NET-idiomatic than EF Core
- Similar performance overhead

**Why rejected:** More complex than EF Core without performance benefits.

### Alternative 3: Raw ADO.NET (NpgsqlConnection + NpgsqlCommand)

**Pros:**

- Absolute maximum performance (~0.5ms queries)
- Full control over everything
- No dependencies

**Cons:**

- Extremely verbose (manual DataReader loops)
- Error-prone (manual type conversion)
- Much more boilerplate

**Why rejected:** Dapper provides 99% of ADO.NET's performance with 10% of the boilerplate.

### Alternative 4: RepoDB (Hybrid ORM)

**Pros:**

- Similar performance to Dapper
- Some ORM features (basic CRUD generation)
- Repository pattern built-in

**Cons:**

- Less mature than Dapper
- Smaller community and ecosystem
- Less tested in production

**Why rejected:** Dapper is more mature and widely adopted.

---

## Implementation Notes

**Project Setup:**

```bash
dotnet add package Dapper
dotnet add package Npgsql
```

**Service Example:**

```csharp
public class VacationService
{
    private readonly string _connectionString;

    public VacationService(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("VacationsDb");
    }

    public async Task<DaySlot?> AllocateDayAsync(string employeeId, string day, string deptIdHex)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            // Find available slot with pessimistic lock
            const string selectSql = @"
              SELECT * FROM day_slots
              WHERE day = @Day AND dept_id_hex = @DeptIdHex AND NOT allocated
              FOR UPDATE SKIP LOCKED
              LIMIT 1";

            var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(
                selectSql,
                new { Day = day, DeptIdHex = deptIdHex },
                transaction
            );

            if (slot == null) throw new NoSlotsAvailableException();

            // Update slot
            const string updateSql = @"
              UPDATE day_slots
              SET allocated = true, employee_id = @EmployeeId
              WHERE id = @Id";

            await connection.ExecuteAsync(
                updateSql,
                new { EmployeeId = employeeId, Id = slot.Id },
                transaction
            );

            // Insert audit event
            const string auditSql = @"
              INSERT INTO audit_events (correlation_id, action, payload)
              VALUES (@CorrelationId, @Action, @Payload::jsonb)";

            await connection.ExecuteAsync(
                auditSql,
                new {
                    CorrelationId = Guid.NewGuid().ToString(),
                    Action = "allocate_day",
                    Payload = JsonSerializer.Serialize(new { employeeId, day, deptIdHex })
                },
                transaction
            );

            await transaction.CommitAsync();
            return slot;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
```

**POCO Example:**

```csharp
public class DaySlot
{
    public int Id { get; set; }
    public DateTime Day { get; set; }
    public string DeptIdHex { get; set; } = "";
    public int SlotIndex { get; set; }
    public bool Allocated { get; set; }
    public string? EmployeeId { get; set; }
    public DateTime CreatedAt { get; set; }
}
```

**Performance Comparison (Artillery load tests):**

- **Dapper (piloto-Net)**: p95 latency ~3ms, throughput ~1000 req/s
- **TypeORM (piloto-NodeJs)**: p95 latency ~25ms, throughput ~400 req/s
- **Raw SQL with Dapper**: Same as Dapper (negligible overhead)

**Timeline:**

- Day 1: Install Dapper and Npgsql
- Day 2: Create DatabaseInitializer with schema SQL
- Day 3: Implement repository pattern with Dapper
- Day 4: Add transaction handling and error recovery
- Day 5: Implement FOR UPDATE SKIP LOCKED queries
- Day 6: Performance testing and optimization

**Dependencies:**

- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL as database

---

## Related Decisions

- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL database selection
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM for piloto-NodeJs
- [ADR-005](005-use-pessimistic-locking.md) - Pessimistic locking strategy

---

## References

- [Dapper Documentation](https://github.com/DapperLib/Dapper)
- [Dapper Tutorial](https://dapper-tutorial.net/)
- [Npgsql with Dapper](https://www.npgsql.org/doc/basic-usage.html)
- [Dapper Performance Benchmarks](https://github.com/DapperLib/Dapper#performance)
- [Dapper vs EF Core Performance](https://docs.microsoft.com/en-us/ef/core/performance/performance-diagnosis)
