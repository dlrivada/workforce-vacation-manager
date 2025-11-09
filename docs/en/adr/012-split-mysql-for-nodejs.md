# ADR-012: MySQL Selection for piloto-NodeJs

**Status:** Accepted

**Date:** 2024-11-10

**Deciders:** Tech Lead, Database Architect, NodeJs Team

**Technical Story:** Selecting relational database for piloto-NodeJs implementation

---

## Context

The piloto-NodeJs implementation needs a relational database management system (RDBMS) to store:

- Day slots (capacity per department and day)
- Audit events (complete audit trail)
- Idempotency keys (prevent duplicate requests)
- Employee data (for testing)

Forces at play:

- **Team familiarity**: Team has extensive experience with MySQL
- **Pessimistic locking**: Must support `FOR UPDATE SKIP LOCKED` for slot allocation
- **ACID transactions**: Required for idempotency and consistency
- **TypeORM compatibility**: Must work well with TypeORM (piloto-NodeJs ORM)
- **Docker availability**: Easy to run in Docker for development
- **Observability**: Prometheus exporter available for monitoring

Context: This ADR documents the MySQL-specific decision for piloto-NodeJs (part of the Node.js modernization phase).

---

## Decision

Use MySQL 8.0+ with InnoDB storage engine specifically for piloto-NodeJs:

**Version:** MySQL 8.0.22+ (8.0.22 is used in docker-compose for stability)

**Storage Engine:** InnoDB (default, provides ACID transactions and row-level locking)

**Key Features Leveraged:**

1. **FOR UPDATE SKIP LOCKED**: Prevents contention during concurrent slot allocation

   ```sql
   SELECT * FROM day_slots
   WHERE day = '2026-01-15' AND dept_id_hex = 'aaa...' AND allocated = 0
   FOR UPDATE SKIP LOCKED
   LIMIT 1;
   ```

2. **ACID Transactions**: Ensures idempotency and consistency

   ```typescript
   await queryRunner.startTransaction();
   try {
     // Check idempotency key, allocate slot, insert audit event
     await queryRunner.commitTransaction();
   } catch (err) {
     await queryRunner.rollbackTransaction();
     throw err;
   }
   ```

3. **JSON Columns**: Store structured data in audit events

   ```sql
   CREATE TABLE audit_events (
     id INT AUTO_INCREMENT PRIMARY KEY,
     payload JSON,
     -- ...
   );
   ```

4. **Indexes**: B-tree indexes for fast lookups

   ```sql
   CREATE INDEX idx_day_dept ON day_slots(day, dept_id_hex);
   CREATE INDEX idx_correlation ON audit_events(correlation_id);
   ```

**Docker Configuration:**

```yaml
# docker-compose.yml
services:
  mysql:
    image: mysql:8.0.22
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations
      MYSQL_USER: app
      MYSQL_PASSWORD: app
    ports:
      - "3306:3306"
    volumes:
      - mysql-data:/var/lib/mysql
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost"]
      interval: 10s
      timeout: 5s
      retries: 5
```

**Observability:**

- **Prometheus Exporter**: `prom/mysqld-exporter` scrapes MySQL metrics
- **Metrics exposed**: Connections, queries/sec, slow queries, replication lag (if applicable)

---

## Consequences

### Positive Consequences

- **Team productivity**: Developers already familiar with MySQL (no learning curve)
- **Mature ecosystem**: Excellent documentation, tooling, and community support
- **TypeORM compatibility**: First-class support in TypeORM with MySQL driver
- **FOR UPDATE SKIP LOCKED**: Critical for non-blocking slot allocation
- **Proven performance**: MySQL handles thousands of TPS in similar workloads
- **Easy local development**: Simple `docker-compose up` for database
- **Good observability**: Prometheus exporter provides detailed metrics

### Negative Consequences

- **Limited JSON indexing**: MySQL JSON indexing less powerful than PostgreSQL JSONB
- **Case sensitivity**: Table names case-sensitive on Linux, not on Windows (requires discipline)
- **Replication complexity**: MySQL replication setup more complex than PostgreSQL
- **Licensing concerns**: MySQL is GPL (Oracle ownership), but not an issue for internal tool

### Neutral Consequences

- **Storage engine choice**: Must use InnoDB (MyISAM doesn't support transactions)
- **Connection pooling**: Need to configure pool size in TypeORM (not automatic)

---

## Alternatives Considered

### Alternative 1: PostgreSQL 16+

**Pros:**

- Superior JSONB indexing and querying
- Better MVCC (Multi-Version Concurrency Control)
- More advanced features (window functions, CTEs, full-text search)
- More permissive license (PostgreSQL license vs GPL)

**Cons:**

- Team less familiar with PostgreSQL (learning curve)
- Slightly more complex Docker setup
- Different SQL dialect (minor differences)

**Why rejected for piloto-NodeJs:** Team familiarity with MySQL outweighs PostgreSQL's advanced features. PostgreSQL is used in piloto-Net instead (see [ADR-018](018-split-postgresql-for-dotnet.md)).

### Alternative 2: MongoDB (NoSQL)

**Pros:**

- Flexible schema (no migrations)
- Excellent for document storage
- Easy to scale horizontally

**Cons:**

- No `FOR UPDATE SKIP LOCKED` (would need application-level locking)
- Transactions added only in 4.0 (less mature)
- Not ideal for relational data (slots belong to days and departments)

**Why rejected:** Slot allocation is fundamentally relational (used in Pilot-0 to demonstrate problems).

### Alternative 3: SQLite

**Pros:**

- Embedded (no separate server)
- Zero configuration
- Perfect for testing

**Cons:**

- Single-writer limitation (bad for concurrent slot allocation)
- No network access (can't connect from multiple containers)
- Not suitable for production

**Why rejected:** Not suitable for concurrent workload testing.

---

## Implementation Notes

**TypeORM Configuration:**

```typescript
// ormconfig.ts
export default {
  type: 'mysql',
  host: process.env.DB_HOST || 'localhost',
  port: parseInt(process.env.DB_PORT || '3306'),
  username: process.env.DB_USER || 'app',
  password: process.env.DB_PASS || 'app',
  database: process.env.DB_NAME || 'vacations',
  entities: ['src/models/**/*.ts'],
  migrations: ['src/migrations/**/*.ts'],
  synchronize: false, // Use migrations instead
  logging: process.env.NODE_ENV === 'development',
  extra: {
    connectionLimit: 10, // Connection pool size
  },
};
```

**Migrations:**

```bash
# Generate migration from entity changes
npm run typeorm:migration:generate -- -n CreateDaySlots

# Run pending migrations
npm run typeorm:migration:run

# Revert last migration
npm run typeorm:migration:revert
```

**FOR UPDATE SKIP LOCKED Example:**

```typescript
// Allocate slot atomically
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('slot.day = :day', { day })
  .andWhere('slot.dept_id_hex = :deptIdHex', { deptIdHex })
  .andWhere('slot.allocated = 0')
  .setLock('pessimistic_write_or_fail') // FOR UPDATE SKIP LOCKED
  .getOne();
```

**Docker Healthcheck:**

Ensures API doesn't start until MySQL is ready:

```yaml
api:
  depends_on:
    mysql:
      condition: service_healthy
```

**Timeline:**

- Day 1: Set up MySQL container and TypeORM configuration
- Day 2: Create entity models and initial migration
- Day 3: Implement pessimistic locking queries
- Day 4: Add Prometheus exporter for observability
- Day 5: Test concurrent slot allocation with Artillery

**Dependencies:**

- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM as data access layer for MySQL

---

## Related Decisions

- [ADR-009](009-mongodb-for-pilot0.md) - MongoDB for Pilot-0 (contrast)
- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL for piloto-Net (contrast)
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM for data access
- [ADR-005](005-use-pessimistic-locking.md) - Pessimistic locking strategy

---

## References

- [MySQL 8.0 Documentation](https://dev.mysql.com/doc/refman/8.0/en/)
- [MySQL FOR UPDATE SKIP LOCKED](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [TypeORM MySQL Support](https://typeorm.io/#/connection-options/mysql--mariadb-connection-options)
- [MySQL JSON Functions](https://dev.mysql.com/doc/refman/8.0/en/json-functions.html)
