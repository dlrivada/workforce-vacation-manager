# Pilot Comparison: Technology Stack and Performance Analysis

**Last Updated:** October 12, 2025

This document provides a comprehensive technical comparison of the three vacation management system implementations: piloto-0 (legacy), piloto-NodeJs, and piloto-Net.

---

## Executive Summary

This project implements the same vacation allocation system in three different technology stacks to demonstrate architectural patterns, evaluate performance characteristics, and document the evolution from a problematic legacy system to production-ready implementations.

```mermaid
timeline
    title Evolution of Vacation Allocation System
    piloto-0 (Legacy): MongoDB + Node.js
                     : Race conditions
                     : No idempotency
                     : Data corruption
    piloto-NodeJs: MySQL + TypeScript
                 : Pessimistic locking
                 : Transaction safety
                 : Production-ready
    piloto-Net: PostgreSQL + C# + Redis
              : HTTP/3 support
              : Advanced caching
              : Superior performance
```

**Key Finding:** While all three pilots implement the same business logic, piloto-Net demonstrates 5-10X better latency stability under realistic concurrent load conditions, making it the recommended choice for production deployment.

---

## Technology Stack Comparison

### Overview Table

| Component | piloto-0 (Legacy) | piloto-NodeJs | piloto-Net |
|-----------|-------------------|---------------|------------|
| **Language** | JavaScript (Node.js) | TypeScript (Node.js 20) | C# 13 (.NET 9) |
| **API Framework** | Express.js | Express.js | ASP.NET Core |
| **Database** | MongoDB 5.0 | MySQL 8.0.22 | PostgreSQL 16 |
| **ORM/Data Access** | Mongoose | TypeORM | Dapper (micro-ORM) |
| **Caching** | None | None | Redis 7 |
| **HTTP Protocol** | HTTP/1.1 | HTTP/1.1, HTTP/2 | HTTP/1.1, HTTP/2, HTTP/3 (QUIC) |
| **Frontend** | Pug Templates (SSR) | React 18 + Vite | Blazor WebAssembly (preferred) + React (alternative) |
| **API Port** | 3001 (HTTP) | 3000 (HTTP) | 5000 (HTTPS) |
| **Frontend Port** | 3001 (same port) | 5173 | 5174 (Blazor), 5175 (React) |
| **Database Port** | 27017 | 3306 | 5432 |
| **Unit Tests** | Mocha + Chai | Jest | xUnit |
| **Load Tests** | Artillery | Artillery | Artillery |
| **Observability** | MongoDB exporter | MySQL exporter, OTLP traces | PostgreSQL exporter, Redis exporter, OTLP traces |

### Detailed Stack Analysis

#### piloto-0 (Legacy)

```mermaid
graph TB
    subgraph "piloto-0 Legacy Stack"
        A[Pug Templates SSR] --> B[Express.js API]
        B --> C[Mongoose ODM]
        C --> D[(MongoDB 5.0)]
    end

    style B fill:#f99,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
```

**Technologies:**

- **Node.js + Express.js**: Single-threaded event loop architecture
- **Pug Templates**: SSR (Server-Side Rendering) frontend with 3 tabs (Worker, HR, Admin)
- **MongoDB**: NoSQL document database without schema enforcement
- **Mongoose**: Object Document Mapper with schema validation
- **Port 3001**: API and frontend on same port (SSR)

**Characteristics:**

- Simple, minimal implementation
- Basic frontend with Bootstrap 5
- No slot-based allocation (legacy approach)
- Limited observability
- **Critical Issues**: Race conditions, no idempotency, non-atomic operations

#### piloto-NodeJs

```mermaid
graph TB
    subgraph "piloto-NodeJs Modern Stack"
        A[React 18 Frontend] --> B[Express.js + TypeScript]
        B --> C[TypeORM]
        C --> D[(MySQL 8.0)]
        B --> E[Prometheus Metrics]
        B --> F[Jaeger Traces]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
```

**Technologies:**

- **TypeScript**: Static typing for improved code quality
- **TypeORM**: Full-featured ORM with migration support
- **MySQL 8.0**: Mature, widely-adopted relational database
- **React + Vite**: Modern frontend with fast development experience

**Characteristics:**

- Type-safe codebase
- Database migrations for schema management
- Comprehensive testing (32 tests)
- Prometheus metrics + OpenTelemetry traces
- Single-threaded event loop concurrency model

#### piloto-Net

```mermaid
graph TB
    subgraph "piloto-Net High-Performance Stack"
        A1[Blazor WebAssembly :5174] --> B[ASP.NET Core + C# 13]
        A2[React Alternative :5175] --> B
        B --> C[Dapper Micro-ORM]
        C --> D[(PostgreSQL 16)]
        B --> E[(Redis 7 Cache)]
        B --> F[Prometheus Metrics]
        B --> G[Jaeger Traces]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
    style E fill:#fc9,stroke:#333,stroke-width:2px
```

**Technologies:**

- **C# 13 + .NET 9**: Compiled, statically-typed language with modern features
- **ASP.NET Core**: Cross-platform, high-performance web framework
- **Dapper**: Lightweight micro-ORM with raw SQL control
- **PostgreSQL 16**: Advanced relational database with robust locking support
- **Redis**: In-memory cache for idempotency keys
- **Blazor WebAssembly (preferred)**: C#-based frontend running in browser (port 5174)
- **React (alternative)**: JavaScript frontend alternative for comparison (port 5175)

**Characteristics:**

- Compiled code with JIT/AOT optimization
- HTTP/3 (QUIC) support for improved network performance
- Multi-threaded ThreadPool architecture
- Aggressive connection pooling
- Auto-generated schema initialization
- Comprehensive testing (30 tests)

---

## Architecture Patterns Comparison

### Concurrency Models

```mermaid
graph TB
    subgraph "Concurrency Models"
        subgraph "piloto-0"
            A1[Single Thread] --> A2[No Locking]
            A2 --> A3[❌ Race Conditions]
        end

        subgraph "piloto-NodeJs"
            B1[Event Loop] --> B2[FOR UPDATE SKIP LOCKED]
            B2 --> B3[✅ Safe Concurrency]
        end

        subgraph "piloto-Net"
            C1[ThreadPool] --> C2[FOR UPDATE SKIP LOCKED]
            C2 --> C3[✅ Safe + Scalable]
        end
    end

    style A3 fill:#f99,stroke:#333
    style B3 fill:#9f9,stroke:#333
    style C3 fill:#9f9,stroke:#333
```

#### piloto-0 (Problematic)

**Approach:** Simple SELECT + UPDATE pattern

```javascript
// PROBLEMATIC CODE - Race conditions possible
const slot = await Slot.findOne({ day, status: 'AVAILABLE' });
if (slot) {
  slot.status = 'ALLOCATED';
  await slot.save();  // ❌ Another request may have taken this slot!
}
```

**Issues:**

- No database-level locking
- Read and write happen separately
- Multiple requests can read the same slot
- Last write wins (silent data loss)

#### piloto-NodeJs (Correct)

**Approach:** Pessimistic locking with transactions

```typescript
// Node.js - TypeORM with pessimistic locking
const queryRunner = this.dataSource.createQueryRunner();
await queryRunner.startTransaction();

const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day AND status = :status', { day, status: 'AVAILABLE' })
  .orderBy('slot_no', 'ASC')
  .setLock('pessimistic_write_or_fail')  // ✅ FOR UPDATE SKIP LOCKED
  .limit(1)
  .getOne();

if (!slot) throw new ConflictException('No slots available');

slot.status = 'ALLOCATED';
await queryRunner.manager.save(slot);
await queryRunner.commitTransaction();
```

**Benefits:**

- Database-level row locking
- Atomic read + write operation
- Clear error when no slots available
- Single-threaded simplicity

#### piloto-Net (Optimal)

**Approach:** Same locking pattern + multi-threading

```csharp
// .NET - Dapper with explicit SQL control
using var connection = new NpgsqlConnection(_connectionString);
await connection.OpenAsync();
using var transaction = await connection.BeginTransactionAsync();

var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE day = @day AND status = 'AVAILABLE'
      ORDER BY slot_no
      LIMIT 1
      FOR UPDATE SKIP LOCKED",  // ✅ PostgreSQL pessimistic lock
    new { day },
    transaction
);

if (slotId == null) throw new ConflictException("No slots available");

await connection.ExecuteAsync(
    "UPDATE day_slots SET status = 'ALLOCATED' WHERE id = @slotId",
    new { slotId },
    transaction
);

await transaction.CommitAsync();
```

**Benefits:**

- Same correctness guarantees as Node.js
- ThreadPool scales across multiple CPU cores
- Lower latency under high concurrency
- Better hardware utilization

### Transaction Handling

| Feature | piloto-0 | piloto-NodeJs | piloto-Net |
|---------|----------|---------------|------------|
| **ACID Transactions** | ❌ No | ✅ Yes | ✅ Yes |
| **Pessimistic Locking** | ❌ No | ✅ FOR UPDATE | ✅ FOR UPDATE SKIP LOCKED |
| **Atomic Week Allocations** | ❌ No (partial weeks) | ✅ Two-phase commit | ✅ Two-phase commit |
| **Automatic Rollback** | ❌ No | ✅ Yes | ✅ Yes |
| **Transaction Isolation** | ❌ No | ✅ READ COMMITTED | ✅ READ COMMITTED |

### Error Handling

```mermaid
flowchart TD
    A[Client Request] --> B{Validate Input}
    B -->|Invalid| C[400 Bad Request]
    B -->|Valid| D{Check Idempotency}
    D -->|Key exists| E[200 OK - Cached]
    D -->|New key| F{Attempt Allocation}
    F -->|Success| G[200 OK - New]
    F -->|No slots| H[409 Conflict]
    F -->|DB error| I[500 Internal Error]

    style C fill:#f99
    style E fill:#9f9
    style G fill:#9f9
    style H fill:#ff9
    style I fill:#f66
```

**Error Responses (All Pilots):**

- `200 OK`: Allocation successful
- `400 Bad Request`: Invalid input (missing fields, invalid dates)
- `409 Conflict`: No slots available (expected under high demand)
- `500 Internal Server Error`: Unexpected system errors

**piloto-0 Issues:**

- Silent failures (no clear error codes)
- Inconsistent responses
- No correlation IDs for debugging

**piloto-NodeJs & piloto-Net:**

- Clear HTTP status codes
- Correlation IDs in all responses
- Structured error messages
- Complete audit trail

### Locking Strategies

**FOR UPDATE SKIP LOCKED Explained:**

```mermaid
sequenceDiagram
    participant T1 as Transaction 1
    participant T2 as Transaction 2
    participant DB as Database

    T1->>DB: BEGIN TRANSACTION
    T1->>DB: SELECT ... FOR UPDATE (slot_3)
    activate DB
    Note over DB: slot_3 LOCKED by T1

    T2->>DB: BEGIN TRANSACTION
    T2->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    Note over DB: slot_3 locked, skip it
    DB-->>T2: Return slot_4 (unlocked)

    T1->>DB: UPDATE slot_3
    T1->>DB: COMMIT
    deactivate DB

    T2->>DB: UPDATE slot_4
    T2->>DB: COMMIT

    Note over T1,T2: Both succeed with different slots
```

**Why this pattern works:**

1. `FOR UPDATE` locks the selected row until transaction completes
2. `SKIP LOCKED` tells other transactions to skip locked rows
3. Each transaction gets a different unlocked slot
4. No waiting, no blocking, no deadlocks
5. Clear error when all slots are locked/taken

---

## Features Comparison

### Core Features Matrix

| Feature | piloto-0 | piloto-NodeJs | piloto-Net |
|---------|----------|---------------|------------|
| **Idempotency Support** | ❌ No | ✅ Database table | ✅ Redis cache (24h TTL) |
| **Two-Phase Week Allocation** | ❌ No | ✅ HELD → ALLOCATED | ✅ HELD → ALLOCATED |
| **Audit Trail** | ❌ No | ✅ audit_events table | ✅ audit_events table |
| **Observability/Metrics** | ⚠️ Basic | ✅ Prometheus + Jaeger | ✅ Prometheus + Jaeger + Redis metrics |
| **Bootstrap Initialization** | ❌ No | ⚠️ Not implemented | ✅ POST /admin/bootstrap |
| **Health Checks** | ⚠️ Basic | ✅ With DB status | ✅ With DB + Redis status |
| **Concurrency Control** | ❌ Race conditions | ✅ Pessimistic locking | ✅ Pessimistic locking |
| **Data Integrity** | ❌ Corrupts under load | ✅ Zero duplicates | ✅ Zero duplicates |
| **Correlation IDs** | ❌ No | ✅ Yes | ✅ Yes |
| **HTTP/3 Support** | ❌ No | ❌ No | ✅ Yes (QUIC) |

### Idempotency Implementation

#### piloto-NodeJs: Database-backed

```typescript
// Check idempotency key in MySQL
const existing = await this.idempotencyRepo.findOne({
  where: { key: idempotencyKey }
});

if (existing) {
  return existing.result;  // Return cached result
}

// Process new request and store result
await queryRunner.manager.save(IdempotencyKey, {
  key: idempotencyKey,
  result: { slotId: slot.id },
  createdAt: new Date()
});
```

**Characteristics:**

- Persistent across API restarts
- Grows over time (cleanup needed)
- Slower lookup (database query)

#### piloto-Net: Redis-backed

```csharp
// Check idempotency key in Redis
var existing = await _redisCache.GetAsync<AllocationResult>(
    $"idempotency:{idempotencyKey}"
);

if (existing != null)
{
    return existing;  // Return cached result
}

// Process new request and cache result
await _redisCache.SetAsync(
    $"idempotency:{idempotencyKey}",
    result,
    TimeSpan.FromHours(24)  // Automatic expiry
);
```

**Characteristics:**

- Automatic expiration (24 hours)
- Fast in-memory lookup
- Lost on Redis restart (acceptable for idempotency)
- Lower database load

### Two-Phase Week Allocation

Both modern pilots implement identical two-phase logic:

```mermaid
stateDiagram-v2
    [*] --> CheckAvailability: Week request
    CheckAvailability --> Phase1_Hold: All 7 days available
    CheckAvailability --> Reject: Any day unavailable

    Phase1_Hold --> Phase2_Allocate: All HELD successfully
    Phase1_Hold --> Timeout: 60 seconds elapsed

    Phase2_Allocate --> [*]: All 7 days ALLOCATED
    Timeout --> [*]: HELD → AVAILABLE
    Reject --> [*]: Return 409 Conflict
```

**Implementation Steps:**

1. **Phase 1:** Lock and mark all 7 days as `HELD` with 60-second timeout
2. **Validation:** If any day fails to lock, rollback entire transaction
3. **Phase 2:** Convert all `HELD` slots to `ALLOCATED` in single transaction
4. **Safety:** Background job releases `HELD` slots after timeout

**Why two phases:**

- Prevents partial week allocations
- Atomic all-or-nothing semantics
- Safe timeout mechanism
- No deadlocks with SKIP LOCKED

---

## Performance Characteristics

### Latency Comparison

#### Artillery Benchmarks (Moderate Load)

| Metric | piloto-NodeJs | piloto-Net |
|--------|---------------|------------|
| **Total Requests** | 20,100 | 1,000 |
| **Success Rate** | 100% | 100% |
| **Mean Latency** | 19.9 ms | 0.4 ms |
| **Median Latency** | 19.1 ms | 0 ms |
| **P95 Latency** | 37 ms | 1 ms |
| **P99 Latency** | 47.9 ms | 1 ms |
| **Max Latency** | 1,936 ms | 18 ms |

```mermaid
graph TD
    subgraph "Response Time Comparison"
        A[Node.js: P99 = 47.9ms]
        B[.NET: P99 = 1ms]
    end

    style A fill:#ff9,stroke:#333
    style B fill:#9f9,stroke:#333
```

#### Grafana Observability - Extreme Concurrent Load

**Test Configuration:**

- 100 concurrent workers (50 per pilot)
- 3 minutes duration
- Test script: `dotnet run --file scripts/EXTREME-load-test.cs`
- Monitoring: Real-time Grafana dashboard

| Metric | piloto-NodeJs | piloto-Net | Winner |
|--------|---------------|------------|--------|
| **Latency p95 (normal load)** | ~50ms | ~15ms | ✅ .NET |
| **Latency p95 (extreme load)** | 500-1000ms | 100-200ms | ✅ **.NET (5-10X better)** |
| **CPU Utilization** | Limited to ~1 core | Scales across multiple cores | ✅ .NET |
| **ThreadPool Threads** | 1 thread (constant) | 10-50+ threads (dynamic) | ✅ .NET |
| **Throughput (extreme load)** | Degrades under stress | Maintains performance | ✅ .NET |

**Key Finding:** Under realistic production conditions with multiple concurrent users competing for limited vacation slots, .NET's ThreadPool architecture provides **5-10X better latency stability** compared to Node.js single-threaded event loop.

### Behavior Under Load

```mermaid
graph LR
    subgraph "Node.js Under Load"
        A1[Single Thread] --> A2[Event Queue Grows]
        A2 --> A3[Latency Increases]
        A3 --> A4[⚠️ 500-1000ms p95]
    end

    subgraph ".NET Under Load"
        B1[ThreadPool] --> B2[Spawn More Threads]
        B2 --> B3[Distribute Work]
        B3 --> B4[✅ 100-200ms p95]
    end

    style A4 fill:#f99
    style B4 fill:#9f9
```

**Node.js Characteristics:**

- Single-threaded event loop
- CPU-bound operations block the event loop
- Limited to one CPU core
- Performance degrades under CPU saturation
- Best for I/O-bound workloads

**.NET Characteristics:**

- Multi-threaded ThreadPool
- Automatic thread scaling based on demand
- Utilizes multiple CPU cores
- Maintains performance under CPU load
- Excellent for CPU-intensive + I/O mixed workloads

### Multi-Core Utilization

| Pilot | Thread Model | Core Usage | Scaling |
|-------|--------------|------------|---------|
| **piloto-0** | Single-threaded | ~1 core | ❌ No |
| **piloto-NodeJs** | Event loop | ~1 core | ⚠️ Requires clustering |
| **piloto-Net** | ThreadPool | All cores | ✅ Automatic |

**Node.js Scaling Options:**

- Cluster module (manual setup)
- Multiple PM2 processes
- Kubernetes horizontal scaling
- Load balancer distribution

**.NET Scaling:**

- Built-in ThreadPool (automatic)
- No code changes required
- Efficient core utilization out of the box

### Memory Footprint

| Pilot | Typical Memory | Characteristics |
|-------|----------------|-----------------|
| **piloto-0** | ~50-100 MB | Minimal, no caching |
| **piloto-NodeJs** | ~100-150 MB | TypeORM overhead |
| **piloto-Net** | ~150-250 MB | Compiled + ThreadPool + Redis |

**Note:** Memory differences are minimal compared to performance benefits.

---

## Problems in piloto-0 (Legacy)

### Critical Issues

```mermaid
graph TB
    root[piloto-0 Critical Problems]
    root --> problem1[Problem 1: Race Conditions]
    root --> problem2[Problem 2: No Idempotency]
    root --> problem3[Problem 3: Non-Atomic Weeks]
    root --> problem4[Problem 4: No Audit Trail]

    problem1 --> p1a[Silent data loss]
    problem1 --> p1b[Last write wins]
    problem1 --> p1c[Corrupt allocations]

    problem2 --> p2a[Network retries = duplicates]
    problem2 --> p2b[Multiple slots per employee]
    problem2 --> p2c[Business rules violated]

    problem3 --> p3a[Partial week allocations]
    problem3 --> p3b[Wasted slots]
    problem3 --> p3c[Inconsistent state]

    problem4 --> p4a[Cannot debug issues]
    problem4 --> p4b[No compliance trail]
    problem4 --> p4c[No system visibility]

    style root fill:#f96,stroke:#333,stroke-width:3px
```

### Problem 1: Race Conditions

**Scenario:** Two employees request last available slot simultaneously

```mermaid
sequenceDiagram
    participant E1 as Employee 1
    participant E2 as Employee 2
    participant DB as MongoDB (piloto-0)

    E1->>DB: SELECT available slots for Dec 25
    E2->>DB: SELECT available slots for Dec 25

    DB-->>E1: slot_3 is AVAILABLE
    DB-->>E2: slot_3 is AVAILABLE

    E1->>DB: UPDATE slot_3 SET employee='EMP1'
    E2->>DB: UPDATE slot_3 SET employee='EMP2'

    Note over DB: ❌ Last write wins!<br/>EMP1 allocation lost
```

**Impact:**

- Silent data corruption
- Employees think they have vacation when they don't
- No error returned to affected employee
- Business disputes and conflicts

### Problem 2: No Idempotency

**Scenario:** Network timeout causes client retry

```mermaid
sequenceDiagram
    participant Client
    participant API as piloto-0
    participant DB

    Client->>API: POST /requests/day (allocate Dec 25)
    API->>DB: Allocate slot_42
    API-->>Client: (timeout, no response)

    Note over Client: Did request succeed?<br/>Retry...

    Client->>API: POST /requests/day (SAME request)
    API->>DB: Allocate slot_43
    API-->>Client: 200 OK

    Note over DB: ❌ Employee has 2 slots for same day!
```

**Impact:**

- Duplicate allocations on network failures
- Business rules violated
- Unfair advantage for some employees
- Database inconsistency

### Problem 3: Non-Atomic Week Allocations

**Scenario:** Week allocation fails on day 4

```mermaid
sequenceDiagram
    participant Client
    participant API as piloto-0
    participant DB

    Client->>API: POST /requests/week (7 days)

    API->>DB: Allocate Dec 25 ✅
    API->>DB: Allocate Dec 26 ✅
    API->>DB: Allocate Dec 27 ✅
    API->>DB: Allocate Dec 28 ❌ FULL!

    API-->>Client: 409 Conflict

    Note over DB: ❌ Partial week allocated<br/>❌ 3 days wasted
```

**Impact:**

- Partial allocations left in database
- Wasted slots (can't form complete week)
- Employee has incomplete vacation
- Manual cleanup required

### Problem 4: No Audit Trail

**Issues:**

- No logging of allocation attempts
- Cannot debug production issues
- No compliance evidence
- No visibility into system behavior

**Impact:**

- Cannot investigate user complaints
- Cannot prove regulatory compliance
- Cannot analyze system performance
- Cannot detect security issues

### How Modern Pilots Fix These

| Problem | Solution in piloto-NodeJs & piloto-Net |
|---------|---------------------------------------|
| **Race Conditions** | FOR UPDATE SKIP LOCKED pessimistic locking |
| **No Idempotency** | Idempotency keys (database/Redis) |
| **Non-Atomic Weeks** | Two-phase commit (HELD → ALLOCATED) |
| **No Audit Trail** | Comprehensive audit_events table |

**See:** `docs/en/architecture/PILOT0_PROBLEMS.md` for detailed analysis and code examples.

---

## When to Choose Each Pilot

### Decision Matrix

```mermaid
flowchart TD
    Start[Choose a Pilot] --> Q1{Team Expertise?}

    Q1 -->|JavaScript/TypeScript| Q2{Expected Load?}
    Q1 -->|C#/.NET| Q4{Budget for Infrastructure?}
    Q1 -->|Learning Both| Q5{Performance Priority?}

    Q2 -->|Low <50 users| NodeJs[✅ piloto-NodeJs]
    Q2 -->|High >100 users| DotNet1[✅ piloto-Net]

    Q4 -->|Standard| DotNet2[✅ piloto-Net]
    Q4 -->|Minimal| Q6{Can scale horizontally?}

    Q5 -->|Critical| DotNet3[✅ piloto-Net]
    Q5 -->|Standard| Q7{Existing Infrastructure?}

    Q6 -->|Yes| NodeJs2[⚠️ piloto-NodeJs + Clustering]
    Q6 -->|No| DotNet4[✅ piloto-Net]

    Q7 -->|Node.js| NodeJs3[✅ piloto-NodeJs]
    Q7 -->|.NET| DotNet5[✅ piloto-Net]
    Q7 -->|None| DotNet6[✅ piloto-Net]

    style NodeJs fill:#ff9
    style NodeJs2 fill:#ff9
    style NodeJs3 fill:#ff9
    style DotNet1 fill:#9f9
    style DotNet2 fill:#9f9
    style DotNet3 fill:#9f9
    style DotNet4 fill:#9f9
    style DotNet5 fill:#9f9
    style DotNet6 fill:#9f9
```

### Choose piloto-NodeJs if

✅ **Team Expertise**

- Team has strong JavaScript/TypeScript skills
- Limited budget for training on new technologies
- Existing Node.js infrastructure and tooling

✅ **Scale Requirements**

- Expected load < 50 concurrent users
- I/O-bound workload with minimal CPU processing
- Can implement horizontal scaling (clustering/load balancing)

✅ **Infrastructure**

- Existing MySQL infrastructure
- Node.js monitoring tools already in place
- Integration with JavaScript ecosystem required

⚠️ **Trade-offs to Accept:**

- Single-threaded performance limitations
- Higher latency under concurrent load (500-1000ms p95 under stress)
- Manual clustering setup for multi-core usage
- Performance degrades under CPU saturation

### Choose piloto-Net if

✅ **Performance Requirements** (Recommended)

- High concurrent load expected (>100 users competing for slots)
- Latency stability is critical for user experience
- Need efficient hardware utilization
- Production workload involves CPU + I/O mixed operations

✅ **Technology Goals**

- Team willing to invest in .NET training
- Want HTTP/3 (QUIC) support
- Need superior observability and debugging tools
- Value compiled code performance benefits

✅ **Scale Requirements**

- Automatic multi-core utilization required
- Need 5-10X better latency under stress (100-200ms p95)
- Vertical scaling preferred (better ROI on server hardware)
- Production-proven performance under concurrent load

✅ **Infrastructure**

- PostgreSQL infrastructure available
- Redis for caching acceptable
- .NET hosting environment (Linux/Windows/Docker)

### Do NOT Choose piloto-0

❌ **Never use for production:**

- Race conditions cause data corruption
- No idempotency support
- Non-atomic operations
- No audit trail
- **Educational purposes only** - demonstrates common concurrency problems

---

## Migration Paths

### From piloto-0 to Modern Pilots

```mermaid
graph TB
    subgraph "Migration Strategy"
        A[piloto-0 Legacy] --> B{Choose Target}
        B --> C[piloto-NodeJs]
        B --> D[piloto-Net]

        C --> E[Migrate Data to MySQL]
        D --> F[Migrate Data to PostgreSQL]

        E --> G[Add Idempotency Keys]
        F --> G

        G --> H[Implement Two-Phase Weeks]
        H --> I[Add Audit Trail]
        I --> J[Production Ready]
    end

    style A fill:#f99
    style J fill:#9f9
```

**Migration Steps:**

1. **Database Migration**
   - Export data from MongoDB
   - Transform to relational schema (day_slots table)
   - Import into target database (MySQL or PostgreSQL)

2. **Add Missing Features**
   - Implement idempotency_keys table
   - Add audit_events table
   - Set up slot status state machine (AVAILABLE, HELD, ALLOCATED)

3. **Update Client Applications**
   - Add Idempotency-Key header to all requests
   - Handle 409 Conflict responses appropriately
   - Implement retry logic with same idempotency key

4. **Testing**
   - Run all unit tests (32 for Node.js, 30 for .NET)
   - Execute stress tests with Artillery
   - Verify zero race conditions
   - Validate idempotency behavior

5. **Cutover**
   - Run both systems in parallel (shadow mode)
   - Compare results for consistency
   - Switch production traffic
   - Monitor metrics closely

### Between Modern Pilots

**Node.js ↔ .NET Migration:**

Both pilots share:

- Identical REST API contracts
- Same database schema concepts
- Same business logic (slot allocation, two-phase weeks)
- Same error handling patterns

**Migration effort:** Low to Medium

- Rewrite business logic in target language
- Adapt ORM/data access patterns
- Port tests to target framework
- Update deployment configurations

---

## Comparative Testing Results

### Unit Test Coverage

| Pilot | Framework | Total Tests | Status |
|-------|-----------|-------------|--------|
| **piloto-0** | Mocha + Chai | 14 | ✅ Passing (2 pending - document problems) |
| **piloto-NodeJs** | Jest | 32 | ✅ 100% passing |
| **piloto-Net** | xUnit | 30 | ✅ 100% passing |

### Stress Test Results

**Concurrency Control Validation:**

| Test | piloto-0 | piloto-NodeJs | piloto-Net |
|------|----------|---------------|------------|
| **100 concurrent requests** | ❌ Race conditions detected | ✅ Zero duplicates | ✅ Zero duplicates |
| **Data integrity** | ❌ Duplicates found | ✅ No duplicates | ✅ No duplicates |
| **Success rate** | ⚠️ Appears 100% (silent failures) | ✅ 100% (clear errors) | ✅ 100% (clear errors) |
| **Idempotency** | ❌ Not supported | ✅ Verified | ✅ Verified |

### Performance Under Extreme Load

**Test:** 100 concurrent workers, 3 minutes, Grafana monitoring

| Metric | piloto-NodeJs | piloto-Net | Improvement |
|--------|---------------|------------|-------------|
| **Mean Latency** | ~100ms | ~50ms | 2X faster |
| **P95 Latency** | 500-1000ms | 100-200ms | **5-10X faster** |
| **CPU Cores Used** | 1 core | Multiple cores | Better utilization |
| **Throughput Stability** | Degrades under load | Maintains performance | More stable |

**Winner:** ✅ **piloto-Net** - Superior performance and scalability

---

## Summary Recommendations

### Production Deployment

**✅ Recommended: piloto-Net**

Based on comprehensive testing including Grafana observability analysis:

1. **Superior Performance**
   - 5-10X better latency stability under concurrent load
   - Maintains 100-200ms p95 when Node.js degrades to 500-1000ms
   - Efficient multi-core utilization

2. **Better Scalability**
   - ThreadPool automatically scales with demand
   - No manual clustering configuration required
   - Better ROI on server hardware

3. **Production-Proven**
   - Handles realistic concurrent workloads excellently
   - HTTP/3 support for improved network performance
   - Redis caching reduces database load

4. **Modern Features**
   - Blazor WebAssembly frontend (C# throughout stack)
   - Advanced observability and debugging
   - Compiled code performance benefits

**⚠️ Alternative: piloto-NodeJs**

Acceptable for production if:

- Team expertise strongly favors JavaScript/TypeScript
- Expected load is consistently low (<50 concurrent users)
- Integration with existing Node.js infrastructure is critical
- Training budget for .NET is unavailable

**Must implement:**

- Clustering for multi-core usage
- Aggressive caching
- Load balancing
- Careful performance monitoring

**❌ Never Use: piloto-0**

Educational reference only - demonstrates concurrency problems to avoid.

---

## References

- `docs/en/architecture/PILOT0_PROBLEMS.md` - Detailed analysis of legacy system issues
- `docs/en/architecture/OVERVIEW.md` - System architecture patterns
- `docs/en/benchmarks/PERFORMANCE_RESULTS.md` - Comprehensive performance testing
- `docs/en/observability/overview.md` - Grafana dashboard descriptions
- `dotnet run --file scripts/EXTREME-load-test.cs` - Concurrent load test script
- `CLAUDE.md` - Project structure and implementation guidelines

---

**Last Updated:** October 12, 2025
