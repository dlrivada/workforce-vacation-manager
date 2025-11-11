# System Architecture Overview

This document describes the high-level architecture of both vacation allocation system implementations.

---

## Core Problem

Multiple employees attempting to book the same vacation slot simultaneously must result in only one successful booking, with others receiving clear feedback that the slot is unavailable.

### Technical Challenges

```mermaid
graph TB
    root[Concurrency Challenges]
    root --> raceConditions[Race Conditions]
    root --> dataIntegrity[Data Integrity]
    root --> idempotency[Idempotency]
    root --> weekAtomicity[Week Atomicity]

    raceConditions --> rc1[Two simultaneous requests]
    raceConditions --> rc2[Read same available slot]
    raceConditions --> rc3[Both attempt to reserve]

    dataIntegrity --> di1[No duplicates in DB]
    dataIntegrity --> di2[Constraints enforced]
    dataIntegrity --> di3[Atomic transactions]

    idempotency --> id1[Network retries]
    idempotency --> id2[Same key = same result]
    idempotency --> id3[No duplicate processing]

    weekAtomicity --> wa1[7 days together or none]
    weekAtomicity --> wa2[Temporary HELD state]
    weekAtomicity --> wa3[Automatic rollback]

    style root fill:#f96,stroke:#333,stroke-width:3px
```

---

## Solution Architecture

Both implementations use proven concurrency control patterns:

### Database Locking Strategy

```mermaid
flowchart TD
    A[Client Request] --> B{Check Idempotency}
    B -->|Key exists| C[Return Cached Result]
    B -->|New key| D[Begin Transaction]
    D --> E[SELECT ... FOR UPDATE SKIP LOCKED]
    E -->|Slot found| F[UPDATE status='ALLOCATED']
    E -->|No slots available| G[Return 409 Conflict]
    F --> H[Save idempotency result]
    H --> I[COMMIT]
    I --> J[Return 200 OK]
    G --> K[ROLLBACK]
    K --> L[Return 409]

    style E fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#9f9,stroke:#333,stroke-width:2px
    style I fill:#9f9,stroke:#333,stroke-width:2px
```

**Node.js Implementation:**

```sql
-- MySQL: Lock row for update, skip if already locked
SELECT * FROM day_slots
WHERE period_id = ? AND dept_id = ? AND day = ?
  AND status = 'AVAILABLE'
FOR UPDATE SKIP LOCKED
LIMIT 1
```

**.NET Implementation:**

```sql
-- PostgreSQL: Same pattern, different syntax
SELECT id FROM day_slots
WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
  AND status = 'AVAILABLE'
ORDER BY slot_no
LIMIT 1
FOR UPDATE SKIP LOCKED
```

**Why this works:**

- `FOR UPDATE` locks the row until transaction commits
- `SKIP LOCKED` allows other requests to proceed with different slots
- Each request only sees unlocked slots
- No race conditions possible

### Transaction Management

```mermaid
sequenceDiagram
    participant Client
    participant API
    participant DB as Database

    Client->>API: POST /requests/day
    activate API
    API->>DB: BEGIN TRANSACTION
    activate DB

    API->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    DB-->>API: slot_id=42, status=AVAILABLE

    API->>DB: UPDATE SET status='ALLOCATED'
    API->>DB: INSERT audit_event
    API->>DB: INSERT idempotency_keys

    API->>DB: COMMIT
    deactivate DB

    API-->>Client: 200 OK {slotId: 42}
    deactivate API

    Note over Client,DB: Entire operation is atomic
```

**Why transactions:**

- Ensure all-or-nothing semantics (especially for week allocations)
- Rollback automatically if any step fails
- Isolate concurrent operations
- Guarantee data consistency

### Idempotency Pattern

```mermaid
graph TB
    subgraph "First Request"
        A[Request: Key=abc-123] --> B{Check key in DB}
        B -->|Not exists| C[Process request]
        C --> D[Allocate slot_id=42]
        D --> E[Save: Key=abc-123, Result=42]
        E --> F[Return 200, slotId=42]
    end

    subgraph "Duplicate Request"
        G[Request: Key=abc-123] --> H{Check key in DB}
        H -->|Exists| I[Read cached result]
        I --> J[Return 200, slotId=42]
    end

    style C fill:#9f9,stroke:#333,stroke-width:2px
    style I fill:#ff9,stroke:#333,stroke-width:2px
```

**How it works:**

1. Check if key exists in `idempotency_keys` table
2. If exists, return cached response immediately
3. If not exists, process request and store result
4. Retries get same result without re-processing

---

## System Components

### Node.js Pilot

```mermaid
graph TB
    subgraph "Node.js Pilot"
        A[HTTP Client] --> B[Express.js :3000]
        B --> C[Correlation Middleware]
        C --> D[Allocation Controller]
        D --> E[Allocation Service]
        E --> F[TypeORM]
        F --> G[(MySQL 8.0)]

        E --> H[Audit Service]
        H --> F

        E --> I[Metrics Service]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style E fill:#f96,stroke:#333,stroke-width:3px
    style G fill:#9cf,stroke:#333,stroke-width:2px
```

**Key Technologies:**

- **Express.js:** Fast, minimalist web framework
- **TypeORM:** Object-Relational Mapping for type-safe database access
- **MySQL 8.0:** Mature, widely-used relational database

**Features:**

- Asynchronous, event-driven architecture
- Basic connection pooling
- Structured logging
- Prometheus metrics

### .NET Pilot

```mermaid
graph TB
    subgraph ".NET Pilot"
        A[HTTP/3 Client] --> B[ASP.NET Core :5000]
        B --> C[Minimal API Endpoints]
        C --> D[VacationService]
        D --> E[Dapper]
        E --> F[(PostgreSQL 16)]

        D --> G[AuditService]
        G --> E

        D --> H[(Redis Cache)]

        B --> I[OpenTelemetry]
    end

    style B fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#9cf,stroke:#333,stroke-width:2px
    style H fill:#fc9,stroke:#333,stroke-width:2px
```

**Key Technologies:**

- **ASP.NET Core:** Cross-platform, high-performance web framework
- **Dapper:** Lightweight, fast micro-ORM
- **PostgreSQL 16:** Advanced, feature-rich relational database
- **Redis:** In-memory cache for idempotency

**Features:**

- Multi-threaded, compiled architecture
- HTTP/3 (QUIC) support
- Aggressive connection pooling
- OpenTelemetry instrumentation

---

## Data Model

Both implementations use identical data schema.

### Core Table: `day_slots`

```mermaid
erDiagram
    day_slots {
        id SERIAL PK
        period_id TEXT FK
        dept_id TEXT FK
        day TEXT
        slot_no INTEGER
        status TEXT
        employee_id TEXT
        held_until TIMESTAMP
        created_at TIMESTAMP
        updated_at TIMESTAMP
    }

    idempotency_keys {
        id SERIAL PK
        key TEXT UK
        result JSON
        created_at TIMESTAMP
    }

    audit_events {
        id SERIAL PK
        correlation_id TEXT
        action TEXT
        details JSON
        created_at TIMESTAMP
    }

    day_slots ||--o{ audit_events : "triggers"
    day_slots ||--o{ idempotency_keys : "creates"
```

```sql
CREATE TABLE day_slots (
    id           SERIAL PRIMARY KEY,
    period_id    TEXT NOT NULL,      -- Vacation period identifier
    dept_id      TEXT NOT NULL,      -- Department identifier
    day          TEXT NOT NULL,      -- Date (YYYY-MM-DD)
    slot_no      INTEGER NOT NULL,   -- Slot number (1-3 per day)
    status       TEXT NOT NULL,      -- AVAILABLE, HELD, ALLOCATED
    employee_id  TEXT,               -- Who booked this slot
    held_until   TIMESTAMP,          -- Expiry for HELD status
    created_at   TIMESTAMP NOT NULL,
    updated_at   TIMESTAMP NOT NULL,

    UNIQUE(period_id, dept_id, day, slot_no)
);
```

**Why this design:**

- `slot_no` allows multiple employees per day (max 3)
- `status` tracks allocation state machine
- `held_until` supports temporary reservations during week booking
- UNIQUE constraint prevents duplicates at database level

### Slot State Machine

```mermaid
stateDiagram-v2
    [*] --> AVAILABLE: Slot created

    AVAILABLE --> HELD: Week start
    AVAILABLE --> ALLOCATED: Day allocation

    HELD --> ALLOCATED: Confirm week
    HELD --> AVAILABLE: Timeout (60s)
    HELD --> AVAILABLE: Manual rollback

    ALLOCATED --> [*]: Final

    note right of HELD
        Temporary state
        Week allocations only
        Automatic timeout
    end note

    note right of ALLOCATED
        Final state
        Not reversible
        Permanent
    end note
```

---

## API Endpoints

Both implementations expose identical REST APIs:

### POST `/requests/day`

Allocate a single vacation day

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

**Responses:**

- `200 OK`: Allocation successful
- `409 Conflict`: No slots available
- `400 Bad Request`: Invalid input

### POST `/requests/week`

Allocate 7 consecutive vacation days

**Request:**

```json
{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-25"
}
```

### Week Allocation Flow (Complex)

```mermaid
sequenceDiagram
    participant C as Client
    participant API
    participant DB

    C->>API: POST /requests/week (7 days)

    Note over API: Phase 1: HOLD
    loop For each day (1-7)
        API->>DB: SELECT ... FOR UPDATE SKIP LOCKED
        alt Slot available
            DB-->>API: slot found
            API->>DB: UPDATE status='HELD', held_until=NOW()+60s
        else No slots
            API->>DB: ROLLBACK
            API-->>C: 409 Conflict
        end
    end

    Note over API: Phase 2: ALLOCATE
    loop For each HELD slot
        API->>DB: UPDATE status='ALLOCATED'
    end

    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT
    API-->>C: 200 OK

    Note over DB: Background timeout job<br/>HELD → AVAILABLE after 60s
```

**Why week booking is complex:**

- Must atomically reserve all 7 days or none
- Uses temporary `HELD` status with timeout
- Prevents deadlocks with SKIP LOCKED
- Automatic rollback if any day fails

---

## Deployment Architecture

### Node.js Deployment

```mermaid
graph TB
    subgraph "Docker Compose Node.js"
        A[node-api:3000] --> B[(MySQL:3306)]
        A --> C[Health Check]

        D[Artillery] -.->|Load tests| A
    end

    subgraph "External Observability"
        E[Jaeger:16686] -.->|Collect traces| A
        F[Prometheus:9090] -.->|Scrape metrics| A
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9cf,stroke:#333,stroke-width:2px
```

**Exposed Ports:**

- `3000` - HTTP API
- `3306` - MySQL (direct access for testing)

### .NET Deployment

```mermaid
graph TB
    subgraph "Docker Compose .NET"
        A[dotnet-api:5000] --> B[(PostgreSQL:5432)]
        A --> C[(Redis:6379)]
        A --> D[Health Check]

        E[Artillery] -.->|Load tests| A
    end

    subgraph "External Observability"
        F[Jaeger:16686] -.->|Collect traces| A
        G[Prometheus:9090] -.->|Scrape metrics| A
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9cf,stroke:#333,stroke-width:2px
    style C fill:#fc9,stroke:#333,stroke-width:2px
```

**Exposed Ports:**

- `5000/tcp` - HTTP/2, HTTP/1.1
- `5000/udp` - HTTP/3 (QUIC)
- `5432` - PostgreSQL (direct access for testing)
- `6379` - Redis (direct access for testing)

**Both deployments use Docker for consistency and portability.**

---

## Error Handling

```mermaid
flowchart TD
    A[Client Request] --> B{Validate Input}
    B -->|Invalid| C[400 Bad Request]
    B -->|Valid| D{Check Idempotency}
    D -->|Key exists| E[200 OK - Cached]
    D -->|New| F{Attempt Allocation}
    F -->|Slot available| G[200 OK - New]
    F -->|No slots| H[409 Conflict - FULL]
    F -->|DB error| I[500 Internal Server Error]

    style C fill:#f99,stroke:#333,stroke-width:2px
    style E fill:#9f9,stroke:#333,stroke-width:2px
    style G fill:#9f9,stroke:#333,stroke-width:2px
    style H fill:#ff9,stroke:#333,stroke-width:2px
    style I fill:#f66,stroke:#333,stroke-width:2px
```

### Error Categories

1. **Client Errors (400-series)**
   - Invalid date formats
   - Missing required fields
   - Malformed identifiers

2. **Business Logic Errors (409)**
   - No slots available
   - Conflicting allocation

3. **Server Errors (500-series)**
   - Database connection failures
   - Unexpected exceptions

**Why clear error codes:**

- Clients can distinguish between retryable and non-retryable errors
- 409 = don't retry (no slots available)
- 500 = retry with exponential backoff

---

## Monitoring & Observability

```mermaid
graph LR
    subgraph "Application"
        A[API] --> B[Metrics /metrics]
        A --> C[Health /health]
        A --> D[Structured Logs]
        A --> E[OpenTelemetry Traces]
    end

    subgraph "Collection"
        B --> F[Prometheus]
        E --> G[Jaeger]
        D --> H[Stdout/Logs]
    end

    subgraph "Visualization"
        F --> I[Grafana]
        G --> J[Jaeger UI]
        H --> K[Log Aggregator]
    end

    style A fill:#f96,stroke:#333,stroke-width:3px
    style F fill:#fc9,stroke:#333,stroke-width:2px
    style G fill:#9cf,stroke:#333,stroke-width:2px
```

**Included Instrumentation:**

- **Health Checks:** `/health` endpoint with DB status
- **Metrics:** Request counts, latencies, error rates
- **Logging:** Structured logs with correlation IDs
- **Tracing:** Request ID tracking through system

---

## Testing Strategy

```mermaid
graph TB
    subgraph "Testing Pyramid"
        A[E2E Tests<br/>Full API]
        B[Integration Tests<br/>DB + Service]
        C[Load Tests<br/>Artillery]
        D[Unit Tests<br/>Business logic]
    end

    A --> B
    B --> C
    C --> D

    style A fill:#f99,stroke:#333,stroke-width:2px
    style B fill:#ff9,stroke:#333,stroke-width:2px
    style C fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#9cf,stroke:#333,stroke-width:2px
```

### Test Levels

1. **Unit Tests:** Business logic validation
2. **Integration Tests:** Database interaction testing
3. **Load Tests:** Performance under concurrency
4. **API Tests:** End-to-end functionality

---

## Design Patterns Used

### 1. Pessimistic Locking

```mermaid
sequenceDiagram
    participant T1 as Transaction 1
    participant T2 as Transaction 2
    participant DB

    T1->>DB: BEGIN
    T1->>DB: SELECT ... FOR UPDATE (slot_1)
    activate DB
    Note over DB: Slot_1 LOCKED

    T2->>DB: BEGIN
    T2->>DB: SELECT ... FOR UPDATE SKIP LOCKED
    Note over DB: Slot_1 locked, return slot_2
    DB-->>T2: slot_2

    T1->>DB: UPDATE slot_1
    T1->>DB: COMMIT
    deactivate DB

    T2->>DB: UPDATE slot_2
    T2->>DB: COMMIT
```

**Advantages:**

- Completely prevents race conditions
- Strong consistency guarantees
- Simple to reason about

**Trade-offs:**

- Potential contention under extreme load
- Requires database support

### 2. Idempotency Pattern

**Purpose:** Safe network retries without duplicates

### 3. Two-Phase Commit

**Purpose:** Atomicity in week allocations (7 days)

### 4. Repository Pattern

**Purpose:** Data access abstraction

---

## Summary

```mermaid
graph TB
    root[Both Architectures]
    root --> correctSolution[Correct Solution]
    root --> productionReady[Production Ready]
    root --> sameGuarantees[Same Guarantees]
    root --> differentImpl[Different Implementation]

    correctSolution --> cs1[FOR UPDATE SKIP LOCKED locking]
    correctSolution --> cs2[Atomic transactions]
    correctSolution --> cs3[Idempotency guaranteed]

    productionReady --> pr1[Complete metrics]
    productionReady --> pr2[Health checks]
    productionReady --> pr3[Structured logging]

    sameGuarantees --> sg1[No race conditions]
    sameGuarantees --> sg2[No duplicates]
    sameGuarantees --> sg3[100% success rate]

    differentImpl --> di1[Node.js: Async + MySQL]
    differentImpl --> di2[.NET: Multi-thread + PostgreSQL]
    differentImpl --> di3[Same REST API]

    style root fill:#f96,stroke:#333,stroke-width:3px
```

**Both architectures solve the core concurrency problem correctly using industry-standard patterns. However, stress testing reveals significant performance differences under realistic production load.**

**Key Takeaway:**

- Different implementation, same correctness guarantees
- Both are functionally production-ready
- **✅ .NET recommended for production** - Superior latency stability under concurrent load (5-10X better under stress)

## Technology Recommendation

**Based on comprehensive testing including Grafana observability analysis:**

✅ **.NET is recommended for production deployment** due to:

1. **Superior Concurrency Handling**
   - Node.js: Single-threaded event loop, limited to ~1 CPU core
   - .NET: Scalable ThreadPool, utilizes multiple cores efficiently

2. **Latency Stability Under Load**
   - Node.js: Degrades to 500-1000ms p95 latency under stress
   - .NET: Maintains 100-200ms p95 latency under stress

3. **Scalability Architecture**
   - Node.js: Performance degrades when single thread saturates
   - .NET: ThreadPool scales gracefully with concurrent users

4. **Production Workload Fit**
   - Vacation management involves multiple concurrent users competing for limited slots
   - .NET's multi-threaded architecture excels in this scenario
   - Better hardware utilization and user experience under realistic conditions

**See:**

- `docs/en/benchmarks/PERFORMANCE_RESULTS.md` - Detailed performance comparison
- `docs/en/observability/overview.md` - Grafana dashboard descriptions
- Grafana dashboard: "Node.js vs .NET Comparative Analysis"
- Test script: `dotnet run --file scripts/EXTREME-load-test.cs`
