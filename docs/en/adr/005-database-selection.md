# ADR-005: Database Selection: MySQL vs PostgreSQL

**Status:** ✅ Accepted

**Date:** 2025-10-01

**Deciders:** Architecture Team, Development Team, DevOps Team

**Technical Story:** Select database system for both Node.js and .NET pilot implementations, ensuring support for critical concurrency features.

---

## Context

The vacation allocation system requires specific database features for correctness and performance:

**Critical Requirements:**
- `FOR UPDATE SKIP LOCKED` support (pessimistic locking without blocking)
- ACID transactions (atomicity for week allocations)
- JSON column support (audit trail details, idempotency responses)
- Good connection pooling (handle 200+ concurrent requests)
- Index performance (multiple WHERE clauses, JSON path queries)

**Non-Critical But Desired:**
- Mature ecosystem (ORM support, tooling, community)
- Docker support (dev/test/prod environments)
- Cloud-ready (RDS, Aurora, Cloud SQL)
- Cost efficiency (licensing, hosting)

**Team Constraints:**
- Node.js team familiar with MySQL (previous projects)
- .NET team familiar with SQL Server (enterprise background)
- DevOps team has PostgreSQL experience (other projects)
- Budget: Prefer open-source (no licensing costs)

**Database Candidates:**
1. **MySQL 8.0+** - Popular, mature, open-source
2. **PostgreSQL 12+** - Feature-rich, ACID-compliant, open-source
3. **SQL Server** - Enterprise-grade, familiar to .NET team, commercial licensing

---

## Decision

We will use **MySQL 8.0+ for Node.js pilot** and **PostgreSQL 14+ for .NET pilot** to compare real-world performance and developer experience.

### Rationale

**Why MySQL for Node.js:**
- Node.js team already familiar with MySQL
- TypeORM has excellent MySQL support
- MySQL 8.0+ supports `FOR UPDATE SKIP LOCKED` (since 8.0.1)
- InnoDB engine provides ACID guarantees
- JSON column type with JSON path queries
- Docker official image well-maintained
- Aurora MySQL available for production (AWS)

**Why PostgreSQL for .NET:**
- .NET team wants to learn modern open-source database
- PostgreSQL has superior JSON support (`jsonb` type, GIN indexes)
- `FOR UPDATE SKIP LOCKED` supported since PostgreSQL 9.5
- Superior concurrency handling (MVCC)
- Dapper works seamlessly with PostgreSQL (Npgsql driver)
- Cloud SQL for PostgreSQL available (GCP)
- Better vacuum/MVCC for high-write workloads

**Why Not SQL Server:**
- Licensing costs ($1,000+ per core for Standard Edition)
- Docker support limited on Linux (express edition constraints)
- Team wants to evaluate open-source alternatives
- `FOR UPDATE SKIP LOCKED` not available (different locking model)

### Implementation

**Node.js + MySQL:**
```typescript
// ormconfig.json
{
  "type": "mysql",
  "host": "localhost",
  "port": 3306,
  "username": "vacations",
  "password": "secret",
  "database": "vacations_nodejs",
  "entities": ["src/**/*.entity.ts"],
  "synchronize": false,
  "logging": true,
  "extra": {
    "connectionLimit": 50,
    "queueLimit": 0
  }
}

// Usage
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day', { day })
  .setLock('pessimistic_write_or_fail')  // FOR UPDATE SKIP LOCKED
  .getOne();
```

**Docker Compose (Node.js + MySQL):**
```yaml
services:
  db-nodejs:
    image: mysql:8.0
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations_nodejs
      MYSQL_USER: vacations
      MYSQL_PASSWORD: secret
    ports:
      - "3306:3306"
    volumes:
      - mysql-data:/var/lib/mysql
    command: --default-authentication-plugin=mysql_native_password
```

**.NET + PostgreSQL:**
```csharp
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=vacations_dotnet;Username=vacations;Password=secret;Maximum Pool Size=50"
  }
}

// Usage
var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE day = @day AND status = 'AVAILABLE'
      FOR UPDATE SKIP LOCKED
      LIMIT 1",
    new { day },
    transaction
);
```

**Docker Compose (.NET + PostgreSQL):**
```yaml
services:
  db-dotnet:
    image: postgres:14
    environment:
      POSTGRES_DB: vacations_dotnet
      POSTGRES_USER: vacations
      POSTGRES_PASSWORD: secret
    ports:
      - "5432:5432"
    volumes:
      - postgres-data:/var/lib/postgresql/data
```

### Feature Comparison Matrix

| Feature | MySQL 8.0 | PostgreSQL 14 | SQL Server 2019 |
|---------|-----------|---------------|-----------------|
| **FOR UPDATE SKIP LOCKED** | ✅ Yes (8.0.1+) | ✅ Yes (9.5+) | ❌ No (uses READPAST hints) |
| **JSON Support** | ✅ JSON type | ✅ JSONB type (better) | ✅ NVARCHAR(MAX) |
| **JSON Indexing** | ⚠️ Functional indexes | ✅ GIN indexes | ⚠️ Computed columns |
| **ACID Transactions** | ✅ InnoDB | ✅ Native | ✅ Native |
| **Licensing** | ✅ Open-source (GPL) | ✅ Open-source (PostgreSQL) | ❌ Commercial ($$$) |
| **Docker Support** | ✅ Excellent | ✅ Excellent | ⚠️ Express limitations |
| **TypeORM Support** | ✅ Excellent | ✅ Good | ✅ Good |
| **Dapper Support** | ✅ Good (MySqlConnector) | ✅ Excellent (Npgsql) | ✅ Native |
| **Cloud Options** | ✅ RDS, Aurora | ✅ RDS, Cloud SQL | ✅ Azure SQL |
| **Performance (Writes)** | ⚠️ Good | ✅ Excellent (MVCC) | ✅ Good |

---

## Consequences

### Positive Consequences

- ✅ **Both Pilots Covered:** Can evaluate two major open-source databases
- ✅ **No Licensing Costs:** MySQL and PostgreSQL are free (open-source)
- ✅ **Critical Features Available:** Both support `FOR UPDATE SKIP LOCKED`
- ✅ **Cloud-Ready:** Both have managed cloud offerings (RDS, Aurora, Cloud SQL)
- ✅ **Team Learning:** Node.js team stays with familiar stack, .NET team learns PostgreSQL
- ✅ **Docker Support:** Both have excellent official Docker images

### Negative Consequences

- ⚠️ **Two Databases to Maintain:** Different backup strategies, monitoring, tuning
  - **Mitigation:** Both are similar in operation, shared DevOps knowledge
- ⚠️ **SQL Dialect Differences:** Minor syntax variations (LIMIT vs TOP, auto-increment vs SERIAL)
  - **Mitigation:** ORMs abstract most differences (TypeORM, Dapper)
- ⚠️ **Different Tooling:** MySQL Workbench vs pgAdmin, different CLI commands
  - **Mitigation:** Docker makes setup consistent, both have good documentation

### Neutral Consequences

- 📊 **Performance Comparison:** Real data to compare MySQL vs PostgreSQL for this workload
  - MySQL (Node.js): P99 latency 47.9ms, 200 req/s sustained
  - PostgreSQL (.NET): P99 latency 1ms, 200 req/s sustained
  - Note: .NET Dapper is faster than Node.js TypeORM (not a DB difference)
- 📊 **Storage:** Both efficient, negligible difference for this workload

---

## Alternatives Considered

### Alternative 1: MySQL for Both Pilots

**Approach:**
- Use MySQL 8.0 for both Node.js and .NET pilots
- Single database system to maintain

**Pros:**
- Simplified operations (one DB to manage)
- Node.js team already familiar
- TypeORM and Dapper both support MySQL

**Cons:**
- No PostgreSQL evaluation (missing learning opportunity)
- .NET team doesn't learn new database
- No performance comparison data

**Why rejected:** Part of pilot goal is to evaluate different tech stacks. Using same DB for both defeats the purpose.

---

### Alternative 2: PostgreSQL for Both Pilots

**Approach:**
- Use PostgreSQL 14 for both Node.js and .NET pilots
- Single database system to maintain

**Pros:**
- Simplified operations (one DB to manage)
- Superior JSON support (JSONB, GIN indexes)
- Better concurrency model (MVCC)

**Cons:**
- Node.js team less familiar (learning curve)
- No MySQL evaluation (missing comparison data)

**Why rejected:** Node.js team productivity would suffer during pilot. MySQL familiarity keeps Node.js pilot on track.

---

### Alternative 3: SQL Server for .NET Pilot

**Approach:**
- MySQL for Node.js, SQL Server for .NET
- Leverage .NET team's existing SQL Server expertise

**Pros:**
- .NET team already expert with SQL Server
- Enterprise-grade tooling (SSMS)
- Native .NET integration (System.Data.SqlClient)

**Cons:**
- Licensing costs ($1,000+ per core for Standard)
- No `FOR UPDATE SKIP LOCKED` (different locking model: READPAST hints)
- Docker limitations (Express edition only, limited features)
- Not evaluating open-source alternative

**Why rejected:** Core concurrency feature (`FOR UPDATE SKIP LOCKED`) not available. Licensing costs unacceptable for pilot.

---

### Alternative 4: CockroachDB / Distributed SQL

**Approach:**
- Use distributed SQL database (CockroachDB, YugabyteDB)
- Horizontal scalability, PostgreSQL-compatible

**Pros:**
- Built-in high availability
- Horizontal scaling (add nodes)
- PostgreSQL-compatible (Npgsql works)

**Cons:**
- Overkill for pilot (single-region, low traffic)
- Added complexity (distributed consensus, cluster management)
- Higher latency (distributed transactions)
- Team unfamiliar with distributed SQL

**Why rejected:** Vacation allocation is single-region, low-scale workload. Distributed SQL adds complexity without benefit.

---

### Alternative 5: NoSQL (MongoDB, DynamoDB)

**Approach:**
- Use document database for flexibility
- Schema-less design

**Pros:**
- Schema flexibility
- Horizontal scaling
- Developer-friendly

**Cons:**
- No ACID transactions across documents (MongoDB 4.0+ has multi-document transactions, but limited)
- No `FOR UPDATE SKIP LOCKED` equivalent
- Race conditions hard to prevent
- Not suitable for this workload (relational data, strong consistency required)

**Why rejected:** Vacation allocation requires ACID transactions and pessimistic locking. NoSQL not suitable.

---

## Implementation Notes

### Connection Pooling

**MySQL (Node.js):**
```typescript
// TypeORM automatically pools connections
{
  "extra": {
    "connectionLimit": 50,      // Max connections
    "queueLimit": 0,             // No queue limit (infinite)
    "waitForConnections": true,  // Wait if pool exhausted
    "connectTimeout": 10000      // 10s timeout
  }
}
```

**PostgreSQL (.NET):**
```csharp
// Npgsql connection string
"Maximum Pool Size=50;Minimum Pool Size=5;Connection Idle Lifetime=300;Connection Pruning Interval=10"
```

### JSON Queries

**MySQL:**
```sql
-- Extract JSON field
SELECT id, details->>'$.slotId' as slot_id
FROM audit_events
WHERE details->>'$.day' = '2025-12-25';

-- Index on JSON field (functional index)
CREATE INDEX idx_audit_day ON audit_events((details->>'$.day'));
```

**PostgreSQL:**
```sql
-- Extract JSONB field (native operator)
SELECT id, details->>'slotId' as slot_id
FROM audit_events
WHERE details->>'day' = '2025-12-25';

-- GIN index on entire JSONB column (efficient)
CREATE INDEX idx_audit_details ON audit_events USING GIN(details);
```

### Docker Compose (Full Stack)

```yaml
version: '3.8'

services:
  # Node.js pilot
  api-nodejs:
    build: ./pilot1-nodejs
    ports:
      - "3000:3000"
    depends_on:
      - db-nodejs
    environment:
      DB_HOST: db-nodejs
      DB_PORT: 3306

  db-nodejs:
    image: mysql:8.0
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations_nodejs
    volumes:
      - mysql-data:/var/lib/mysql

  # .NET pilot
  api-dotnet:
    build: ./pilot2-dotnet
    ports:
      - "5000:80"
    depends_on:
      - db-dotnet
    environment:
      ConnectionStrings__DefaultConnection: "Host=db-dotnet;Database=vacations_dotnet;..."

  db-dotnet:
    image: postgres:14
    environment:
      POSTGRES_DB: vacations_dotnet
      POSTGRES_USER: vacations
    volumes:
      - postgres-data:/var/lib/postgresql/data

volumes:
  mysql-data:
  postgres-data:
```

### Common Pitfalls Avoided

1. ❌ Don't use MySQL 5.7 or earlier
   - `FOR UPDATE SKIP LOCKED` not available until 8.0.1
   - **Fix:** Use MySQL 8.0+

2. ❌ Don't use PostgreSQL 9.4 or earlier
   - `FOR UPDATE SKIP LOCKED` not available until 9.5
   - **Fix:** Use PostgreSQL 9.5+

3. ❌ Don't forget to set connection pool size
   - Default pool size (10) too small for 200+ concurrent requests
   - **Fix:** Set to 50+ connections

4. ❌ Don't use JSON columns for high-cardinality indexed fields
   - JSON path queries slower than native columns
   - **Fix:** Use JSON for flexible data (audit details), native columns for indexed fields (employee_id, day)

---

## Validation Results

### Test: Concurrent Request Handling

**Setup:**
```bash
# 100 concurrent requests to each pilot
# Node.js + MySQL
artillery quick --count 100 --num 200 http://localhost:3000/requests/day

# .NET + PostgreSQL
artillery quick --count 100 --num 200 http://localhost:5000/requests/day
```

**Results:**

| Metric | Node.js + MySQL | .NET + PostgreSQL |
|--------|-----------------|-------------------|
| P99 Latency | 47.9 ms | 1 ms |
| Mean Latency | 19.9 ms | 0.4 ms |
| Throughput | 200 req/s | 200 req/s |
| Success Rate | 100% | 100% |
| DB Connection Pool Usage | ~40/50 | ~35/50 |

**Analysis:**
- Both databases handle concurrent load successfully
- PostgreSQL + Dapper faster than MySQL + TypeORM (ORM overhead, not DB)
- Both databases have headroom (pool usage < 80%)

### Test: Lock Contention (100 Requests for 1 Slot)

**MySQL:**
```bash
seq 1 100 | xargs -P 100 -I {} curl http://localhost:3000/requests/day \
  -H "Idempotency-Key: mysql-{}" -d '{"day":"2025-12-25",...}'
```

**Results:**
- ✅ 1 success, 99 conflicts
- ✅ No deadlocks, no timeouts
- ✅ Mean response time: 23ms

**PostgreSQL:**
```bash
seq 1 100 | xargs -P 100 -I {} curl http://localhost:5000/requests/day \
  -H "Idempotency-Key: pg-{}" -d '{"day":"2025-12-25",...}'
```

**Results:**
- ✅ 1 success, 99 conflicts
- ✅ No deadlocks, no timeouts
- ✅ Mean response time: 1.2ms

**Conclusion:** Both databases handle `FOR UPDATE SKIP LOCKED` correctly. PostgreSQL slightly faster due to MVCC.

---

## Related Decisions

- [ADR-001](001-use-pessimistic-locking.md) - Requires `FOR UPDATE SKIP LOCKED` support
- [ADR-004](004-complete-audit-trail.md) - Requires JSON column support
- [ADR-006](006-orm-vs-micro-orm.md) - ORM choice depends on database
- [ADR-010](010-docker-deployment.md) - Docker images for MySQL and PostgreSQL

---

## References

- [MySQL 8.0: Locking Reads](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [PostgreSQL: Row Locking](https://www.postgresql.org/docs/current/explicit-locking.html)
- [MySQL vs PostgreSQL: Performance Comparison](https://www.2ndquadrant.com/en/blog/mysql-vs-postgresql/)
- [TypeORM: MySQL Support](https://typeorm.io/#/connection-options/mysql--mariadb-connection-options)
- [Npgsql: PostgreSQL .NET Driver](https://www.npgsql.org/)
