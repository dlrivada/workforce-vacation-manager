# ADR-009: MongoDB Selection for Pilot-0

**Status:** Accepted

**Date:** 2024-09-01

**Deciders:** Architecture team

**Technical Story:** Initial technology selection for baseline implementation

---

## Context

Pilot-0 serves as the baseline implementation to document the vacation allocation system requirements and demonstrate a working solution rapidly. We need a database that:

- Allows rapid prototyping without rigid schema definition
- Supports flexible data models during requirements discovery
- Provides familiar query patterns for JavaScript developers
- Can handle document-oriented data (employees, departments, slots)
- Integrates easily with Node.js

The baseline implementation prioritizes speed of development over production-grade features, as its purpose is to:

1. Validate business requirements
2. Provide a working reference for comparison
3. Document architectural problems that arise from pre-modern patterns

---

## Decision

Use **MongoDB 5.0+** as the database for Pilot-0 with the following structure:

- **Collections:**
  - `employees` - Worker and HR records
  - `dept_caps` - Department capacity configurations
  - `day_slots` - Daily vacation allocations
  - `audit_events` - Audit trail for all operations
  - `guaranteed_weeks` - Pre-allocated week slots

- **Driver:** Native MongoDB Node.js driver 4.x
- **Connection:** Direct connection to single MongoDB instance (no replica set for baseline)
- **Schema validation:** Minimal, relying on application-level validation

```javascript
// Example document structure
{
  "_id": ObjectId("..."),
  "deptIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "day": ISODate("2026-12-25T00:00:00Z"),
  "slot": 1,
  "empIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "createdAt": ISODate("2024-09-15T10:30:00Z")
}
```

---

## Consequences

### Positive Consequences

- **Rapid Development**: Schema-less nature allows iterating on data model quickly
- **Familiar JavaScript Integration**: Native objects map directly to documents
- **Rich Query Language**: MongoDB's aggregation pipeline useful for analytics
- **Low Setup Overhead**: Single Docker container, no migration tooling needed
- **Document Model Fits Domain**: Nested documents work well for department structures

### Negative Consequences

- **No Row-Level Locking**: MongoDB lacks `FOR UPDATE SKIP LOCKED` causing race conditions during high-concurrency slot allocation
- **Limited Transaction Support**: Single-document atomicity only; multi-document transactions require replica set (not used in baseline)
- **Eventual Consistency Risks**: Without proper locking, duplicate allocations occur under load
- **Performance Under Contention**: Document-level locks cause contention when multiple workers target same day/department

### Neutral Consequences

- **Migration Path**: Future pilots (piloto-NodeJs, piloto-Net) will use relational databases with proper row-level locking
- **Learning Value**: MongoDB's limitations in this use case become teaching moments documented in [PILOT0_PROBLEMS.md](../../architecture/PILOT0_PROBLEMS.md)

---

## Alternatives Considered

### Alternative 1: PostgreSQL

**Pros:**

- Row-level locking with `FOR UPDATE SKIP LOCKED`
- ACID transactions out of the box
- Strong consistency guarantees
- Better concurrency control

**Cons:**

- Requires schema migrations and planning upfront
- Slower initial development during requirements discovery
- More complex setup for Node.js developers unfamiliar with SQL

**Why rejected:** Pilot-0 prioritizes rapid prototyping over production features. PostgreSQL's strengths (which are critical for production) would slow down initial development. These strengths are leveraged in piloto-Net instead.

### Alternative 2: MySQL

**Pros:**

- ACID transactions and row-level locking
- Wide adoption and tooling
- Good Node.js integration (mysql2 driver)

**Cons:**

- Similar schema rigidity as PostgreSQL
- Less advanced locking features than PostgreSQL (no `SKIP LOCKED` until 8.0)
- Slower prototyping phase

**Why rejected:** Same reasoning as PostgreSQL, plus MySQL's locking features lag behind PostgreSQL. MySQL is used in piloto-NodeJs to demonstrate a middle ground.

### Alternative 3: SQLite

**Pros:**

- Zero configuration
- Serverless (file-based)
- ACID compliant

**Cons:**

- Poor concurrency (database-level locking only)
- Not suitable even for baseline testing of concurrent allocations
- Limited scalability

**Why rejected:** SQLite's concurrency limitations are worse than MongoDB's, making it unsuitable for demonstrating the allocation problem under load.

---

## Implementation Notes

- MongoDB runs in Docker using official `mongo:5.0` image
- Connection string: `mongodb://mongo:27017/vacations`
- No authentication in development environment (Docker internal network)
- Indexes created on application startup:

  ```javascript
  db.day_slots.createIndex({ deptIdHex: 1, day: 1, slot: 1 }, { unique: true });
  db.employees.createIndex({ empIdHex: 1 }, { unique: true });
  ```

- Prometheus exporter: `percona/mongodb_exporter` for observability
- Data persistence: Docker volume `pilot0-mongo-data`

**Timeline:**

- 2024-09-01: Initial MongoDB setup
- 2024-09-15: All collections and indexes defined
- 2024-10-01: Race condition problems documented
- 2025-01-05: Comparison with relational DB pilots begins

---

## Related Decisions

- [ADR-005](005-use-pessimistic-locking.md) - Documents the locking problem this decision creates
- [ADR-010](010-nodejs-platform-pilot0.md) - Node.js platform choice for Pilot-0
- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL selection for piloto-NodeJs (contrast)
- [ADR-018](018-split-postgresql-for-dotnet.md) - PostgreSQL selection for piloto-Net (contrast)
- [ADR-007](007-two-phase-commit-for-weeks.md) - Week allocation atomicity problems stemming from MongoDB limitations

---

## References

- [MongoDB Node.js Driver Documentation](https://mongodb.github.io/node-mongodb-native/)
- [MongoDB Transactions Documentation](https://www.mongodb.com/docs/manual/core/transactions/)
- [Pilot-0 Problems Documentation](../../architecture/PILOT0_PROBLEMS.md)
- [MongoDB Best Practices for Node.js](https://www.mongodb.com/docs/drivers/node/current/fundamentals/connection/)
