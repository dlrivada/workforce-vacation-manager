# ADR-018: PostgreSQL Selection for piloto-Net

**Status:** Accepted

**Date:** 2025-01-08

**Deciders:** Tech Lead, .NET Team Lead, Database Architect

**Technical Story:** Selecting relational database for piloto-Net implementation with advanced features

---

## Context

The piloto-Net implementation needs a relational database management system (RDBMS) to store:

- Day slots (capacity per department and day)
- Audit events (complete audit trail with structured data)
- Idempotency keys (prevent duplicate requests)
- Employee data (for testing)

Forces at play:

- **Learning opportunity**: Team wants to explore modern open-source database
- **Pessimistic locking**: Must support `FOR UPDATE SKIP LOCKED` for slot allocation
- **ACID transactions**: Required for idempotency and consistency
- **Npgsql compatibility**: Must work well with Npgsql (.NET PostgreSQL driver)
- **Advanced features**: Team interested in JSONB, MVCC, and advanced indexing
- **Observability**: Prometheus exporter available for monitoring

---

## Decision

Use PostgreSQL 16+ specifically for piloto-Net:

**Version:** PostgreSQL 16.0+ (latest stable)

**Key Features Leveraged:**

1. **FOR UPDATE SKIP LOCKED**: Non-blocking pessimistic locking for concurrent slot allocation

   ```sql
   SELECT * FROM day_slots
   WHERE day = '2026-01-15' AND dept_id_hex = 'aaa...' AND allocated = false
   FOR UPDATE SKIP LOCKED
   LIMIT 1;
   ```

2. **ACID Transactions**: Multi-statement atomic operations

   ```csharp
   await using var transaction = await connection.BeginTransactionAsync();
   try {
     // Check idempotency key, allocate slot, insert audit event
     await transaction.CommitAsync();
   } catch {
     await transaction.RollbackAsync();
     throw;
   }
   ```

3. **JSONB Columns**: Efficient storage and querying of structured data

   ```sql
   CREATE TABLE audit_events (
     id SERIAL PRIMARY KEY,
     payload JSONB,
     -- Query with: WHERE payload @> '{"action": "allocate_day"}'
   );
   ```

4. **MVCC (Multi-Version Concurrency Control)**: Superior read concurrency
   - Readers never block writers
   - Writers never block readers
   - Better performance under concurrent load

5. **Advanced Indexing**: GIN indexes for JSONB, partial indexes, expression indexes

   ```sql
   CREATE INDEX idx_audit_action ON audit_events USING GIN (payload);
   CREATE INDEX idx_allocated ON day_slots(day, dept_id_hex) WHERE NOT allocated;
   ```

**Docker Configuration:**

```yaml
# docker-compose.yml
services:
  postgres:
    image: postgres:16
    environment:
      POSTGRES_DB: vacations
      POSTGRES_USER: app
      POSTGRES_PASSWORD: app
    ports:
      - "5432:5432"
    volumes:
      - postgres-data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U app -d vacations"]
      interval: 10s
      timeout: 5s
      retries: 5
```

**Observability:**

- **Prometheus Exporter**: `prometheuscommunity/postgres-exporter` scrapes metrics
- **Metrics exposed**: Connections, transactions/sec, cache hit ratio, table sizes, query performance

---

## Consequences

### Positive Consequences

- **Superior MVCC**: Better read concurrency than MySQL (no read locks)
- **Advanced JSONB**: Fast querying of structured data with GIN indexes and `@>` operator
- **Partial indexes**: Index only unallocated slots (`WHERE NOT allocated`) for efficiency
- **Excellent Npgsql driver**: First-class .NET support with async/await throughout
- **Learning opportunity**: Team learns modern, popular open-source database
- **Permissive license**: PostgreSQL license (more permissive than MySQL's GPL)
- **Better full-text search**: Superior to MySQL for text search scenarios (if needed later)

### Negative Consequences

- **Team learning curve**: Team less familiar with PostgreSQL (mitigated by good documentation)
- **Different SQL dialect**: Minor syntax differences from MySQL (e.g., `SERIAL` vs `AUTO_INCREMENT`)
- **Configuration complexity**: More tuning options than MySQL (can be overwhelming)
- **Vacuum overhead**: MVCC requires periodic VACUUM for cleanup (automatic but worth monitoring)

### Neutral Consequences

- **Case sensitivity**: PostgreSQL lowercases unquoted identifiers (use quotes for mixed case)
- **Schema concept**: PostgreSQL has schemas (default: `public`), MySQL uses databases
- **Connection pooling**: Need to configure pool in Npgsql (same as MySQL with TypeORM)

---

## Alternatives Considered

### Alternative 1: MySQL 8.0+

**Pros:**

- Team very familiar (no learning curve)
- Excellent TypeORM support
- Proven in production

**Cons:**

- Less advanced JSONB features
- Traditional locking (more blocking than MVCC)
- GPL license

**Why rejected for piloto-Net:** Team wants to learn PostgreSQL's advanced features. MySQL is used in piloto-NodeJs instead (see [ADR-012](012-split-mysql-for-nodejs.md)).

### Alternative 2: SQL Server (Microsoft SQL Server)

**Pros:**

- Native .NET integration (SqlClient)
- Excellent tooling (SSMS, SQL Profiler)
- Team may be familiar from enterprise work

**Cons:**

- Expensive licensing (even Express has limitations)
- Heavier resource usage
- No `FOR UPDATE SKIP LOCKED` equivalent (would need application-level locking)

**Why rejected:** Not open-source, licensing costs, and lack of `SKIP LOCKED` support.

### Alternative 3: SQLite

**Pros:**

- Embedded (no server)
- Zero configuration
- Great for testing

**Cons:**

- Single writer (terrible for concurrent slot allocation)
- No network access (can't connect from multiple containers)
- Not production-ready for this workload

**Why rejected:** Not suitable for concurrent multi-user scenario.

---

## Implementation Notes

**Npgsql Configuration:**

```csharp
// appsettings.json
{
  "ConnectionStrings": {
    "VacationsDb": "Host=localhost;Port=5432;Database=vacations;Username=app;Password=app;Pooling=true;MinPoolSize=5;MaxPoolSize=20;"
  }
}

// Startup.cs (not used, since we use Dapper)
// For reference only:
services.AddDbContext<VacationDbContext>(options =>
    options.UseNpgsql(Configuration.GetConnectionString("VacationsDb")));
```

**Dapper with Npgsql:**

```csharp
using Npgsql;

await using var connection = new NpgsqlConnection(_connectionString);
await connection.OpenAsync();

const string sql = @"
  SELECT * FROM day_slots
  WHERE day = @Day AND dept_id_hex = @DeptIdHex AND NOT allocated
  FOR UPDATE SKIP LOCKED
  LIMIT 1";

var slot = await connection.QuerySingleOrDefaultAsync<DaySlot>(sql, new { Day = day, DeptIdHex = deptIdHex });
```

**Schema Initialization (Dapper approach):**

```csharp
// src/Api/Data/DatabaseInitializer.cs
const string createTableSql = @"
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

await connection.ExecuteAsync(createTableSql);
```

**JSONB Audit Trail:**

```sql
CREATE TABLE audit_events (
  id SERIAL PRIMARY KEY,
  correlation_id VARCHAR(64) NOT NULL,
  action VARCHAR(64) NOT NULL,
  payload JSONB NOT NULL,
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX idx_correlation ON audit_events(correlation_id);
CREATE INDEX idx_payload ON audit_events USING GIN (payload);

-- Query example: Find all allocations for department 'aaa...'
SELECT * FROM audit_events
WHERE payload @> '{"deptIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}';
```

**Docker Healthcheck:**

```yaml
api:
  depends_on:
    postgres:
      condition: service_healthy
```

**Timeline:**

- Day 1: Set up PostgreSQL container and Npgsql configuration
- Day 2: Create schema with DatabaseInitializer (Dapper approach)
- Day 3: Implement pessimistic locking queries with `FOR UPDATE SKIP LOCKED`
- Day 4: Add JSONB audit trail with GIN indexes
- Day 5: Set up Prometheus exporter for PostgreSQL metrics
- Day 6: Test concurrent slot allocation with Artillery

**Dependencies:**

- [ADR-020](020-split-dapper-for-dotnet.md) - Dapper as micro-ORM for PostgreSQL access

---

## Related Decisions

- [ADR-009](009-mongodb-for-pilot0.md) - MongoDB for piloto-0 (baseline implementation)
- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL for piloto-NodeJs
- [ADR-020](020-split-dapper-for-dotnet.md) - Dapper for data access
- [ADR-005](005-use-pessimistic-locking.md) - Pessimistic locking strategy

---

## References

- [PostgreSQL 16 Documentation](https://www.postgresql.org/docs/16/index.html)
- [PostgreSQL FOR UPDATE SKIP LOCKED](https://www.postgresql.org/docs/16/sql-select.html#SQL-FOR-UPDATE-SHARE)
- [Npgsql Documentation](https://www.npgsql.org/doc/index.html)
- [PostgreSQL JSONB Operators](https://www.postgresql.org/docs/16/functions-json.html)
- [PostgreSQL MVCC Explained](https://www.postgresql.org/docs/16/mvcc-intro.html)
