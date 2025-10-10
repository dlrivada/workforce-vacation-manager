# Technical Operations Use Cases - Vacation Allocation System

**User Role:** DevOps / SRE / Technical Operations
**Primary Goal:** Ensure system reliability, observability, and rapid incident response
**Systems:** Vacation API, Databases, Observability Stack (Prometheus, Grafana, Jaeger, Loki)

---

## Use Case Overview

```mermaid
graph TD
    A[Tech Ops] --> B[Monitor Opening Window]
    A --> C[Investigate Performance Issues]
    A --> D[Handle Incidents]
    A --> E[System Health Checks]

    B --> F[Watch Metrics Dashboard]
    B --> G[Alert on Thresholds]

    C --> H[Analyze Traces]
    C --> I[Query Metrics]
    C --> J[Review Logs]

    D --> K[Database Connection Pool]
    D --> L[API Timeout Issues]
    D --> M[Resource Exhaustion]

    style F fill:#9cf,stroke:#333,stroke-width:2px
    style H fill:#f96,stroke:#333,stroke-width:2px
    style K fill:#f66,stroke:#333,stroke-width:2px
```

---

## UC-TECH01: Monitor Opening Window (High Traffic Event)

### Description
Technical operations team actively monitors system during vacation period opening window when 1000+ employees request simultaneously.

### Scenario
**Event:** Vacation period opens at 8:00 AM on Monday
**Expected Load:** 1000+ employees requesting in first 5 minutes
**Criticality:** HIGH - Business-critical event

### Pre-Event Preparation

```mermaid
sequenceDiagram
    participant Ops as Tech Ops
    participant Grafana
    participant Prom as Prometheus
    participant API as Vacation API
    participant DB as Database

    Note over Ops: 7:45 AM - 15 min before opening

    Ops->>Grafana: Open "Opening Window" dashboard
    Ops->>Prom: Verify all targets UP
    Prom-->>Ops: ✅ API: UP, DB: UP, Redis: UP

    Ops->>API: GET /health
    API-->>Ops: 200 OK {status: "healthy"}

    Ops->>DB: Check connection pool
    DB-->>Ops: Active: 5, Idle: 95, Total: 100 ✅

    Note over Ops: System ready - standing by
```

**Pre-Flight Checklist:**
- ✅ Grafana dashboard loaded ("Opening Window" view)
- ✅ All Prometheus targets UP (API, DB, Redis)
- ✅ Health checks passing (API /health → 200 OK)
- ✅ Database connection pool healthy
- ✅ Alert rules active (P99 latency, error rate, connection pool)
- ✅ PagerDuty/Slack integration confirmed
- ✅ Incident response team on standby
- ✅ Runbooks accessible

---

### During Opening Window (8:00-8:15 AM)

```mermaid
graph TB
    subgraph "Grafana Dashboard - Real Time"
        A[Request Rate<br/>0 → 200 req/s] --> B[Response Time<br/>P50: 20ms, P99: 50ms]
        B --> C[Success Rate<br/>200: 10%, 409: 90%]
        C --> D[DB Connections<br/>Active: 85/100]
        D --> E[Error Rate<br/>5xx: 0%]
    end

    style A fill:#9f9,stroke:#333,stroke-width:2px
    style B fill:#9f9,stroke:#333,stroke-width:2px
    style C fill:#9f9,stroke:#333,stroke-width:2px
    style D fill:#ff9,stroke:#333,stroke-width:2px
    style E fill:#9f9,stroke:#333,stroke-width:2px
```

**Key Metrics to Monitor:**

#### 1. Request Rate
```promql
# Query: Requests per second
rate(http_requests_total[1m])
```

**Expected Values:**
- 8:00:00-8:00:10: 200-300 req/s (peak)
- 8:00:10-8:01:00: 100-150 req/s (sustained)
- 8:01:00-8:05:00: 50-75 req/s (declining)

**Alert Threshold:** > 400 req/s (capacity planning needed)

---

#### 2. Response Time (Latency)
```promql
# Query: P99 latency in milliseconds
histogram_quantile(0.99,
  rate(http_request_duration_seconds_bucket[1m])
) * 1000
```

**Expected Values:**
- P50: < 50ms
- P95: < 100ms
- P99: < 200ms

**Alert Thresholds:**
- ⚠️ WARNING: P99 > 200ms
- 🚨 CRITICAL: P99 > 500ms

---

#### 3. HTTP Status Codes
```promql
# Query: Success rate percentage
100 * sum(rate(http_requests_total{status="200"}[1m]))
  / sum(rate(http_requests_total[1m]))
```

**Expected Distribution:**
- 200 OK: ~0.3% (3 slots filled out of 1000 requests)
- 409 Conflict: ~99.7% (expected - slots full)
- 400 Bad Request: ~0% (validation errors)
- 500 Server Error: ~0% (MUST be zero)

**Alert Thresholds:**
- 🚨 CRITICAL: Any 5xx errors > 0.1%
- ⚠️ WARNING: 400 errors > 1%

---

#### 4. Database Connection Pool
```promql
# Query: Active database connections
database_connections_active

# Query: Connection pool utilization
100 * database_connections_active / database_connections_max
```

**Expected Values:**
- Active connections: 70-90 (out of 100)
- Pool utilization: 70-90%

**Alert Thresholds:**
- ⚠️ WARNING: Utilization > 90%
- 🚨 CRITICAL: Utilization > 95% (risk of exhaustion)

---

#### 5. Error Rate
```promql
# Query: Error rate (5xx responses)
rate(http_requests_total{status=~"5.."}[1m])
```

**Expected Value:** 0 errors/sec

**Alert Threshold:**
- 🚨 CRITICAL: > 0.1 errors/sec (immediate investigation)

---

### Example: Normal Opening Window

**Grafana Dashboard View (8:00-8:15 AM):**

```
┌─────────────────────────────────────────────────────────────┐
│ Opening Window Dashboard - Dec 1, 2025 8:00 AM            │
├─────────────────────────────────────────────────────────────┤
│ Request Rate              Response Time P99                │
│ ▁▂▅█▇▅▃▂▁▁▁               ▁▁▁▂▂▃▃▂▂▁▁                      │
│ Peak: 287 req/s           Peak: 95ms                       │
│ Current: 12 req/s         Current: 18ms                    │
│                                                             │
│ Status Code Distribution  Database Connections             │
│ 200: 0.3% (3 requests)    ▁▂▅█████▇▅▃▂▁                    │
│ 409: 99.7% (997 requests) Active: 85/100                   │
│ 5xx: 0% ✅                Utilization: 85% ✅               │
│                                                             │
│ Error Rate                Allocation Results               │
│ 0.00 errors/sec ✅        Success: 3 (0.3%)                │
│ SLA: 100% ✅              Conflict: 997 (99.7%)            │
└─────────────────────────────────────────────────────────────┘

STATUS: ✅ ALL SYSTEMS NORMAL
```

**Tech Ops Action:** Continue monitoring, no intervention needed

---

### Example: Degraded Performance (Alert)

**Scenario:** Response time P99 exceeds 200ms threshold

**Grafana Alert:**
```
🔔 ALERT: High Latency Detected
  Metric: http_request_duration_p99
  Current Value: 315ms
  Threshold: 200ms
  Severity: WARNING
  Time: 2025-12-01 08:02:15
```

**Investigation Steps:**

```mermaid
sequenceDiagram
    participant Ops as Tech Ops
    participant Grafana
    participant Prom as Prometheus
    participant Jaeger
    participant DB as Database

    Note over Ops: Alert: P99 > 200ms

    Ops->>Grafana: Check dashboard
    Grafana-->>Ops: P99: 315ms<br/>DB connections: 98/100

    Ops->>Prom: Query connection pool
    Prom-->>Ops: Utilization: 98% ⚠️

    Ops->>Jaeger: Find slow traces
    Jaeger-->>Ops: Trace abc-123: 2.3s<br/>Lock wait time: 2.1s

    Ops->>DB: Check active queries
    DB-->>Ops: 15 queries waiting on locks

    Note over Ops: Root cause: Lock contention<br/>Action: Monitor, may need scaling
```

**Analysis:**
1. **Symptom:** P99 latency increased to 315ms
2. **Immediate Check:** Database connection pool at 98%
3. **Deep Dive:** Jaeger traces show lock wait times
4. **Root Cause:** High concurrency causing lock contention
5. **Decision:** Monitor closely, acceptable during peak load

**Resolution:**
- Latency returns to normal as request rate decreases
- No action needed (expected behavior under extreme load)
- Document for capacity planning

---

## UC-TECH02: Investigate Performance Degradation

### Description
Tech ops investigates sudden performance degradation using observability tools.

### Scenario
**Alert:** "API P99 latency > 500ms for 5 minutes"
**Time:** 10:30 AM (normal business hours, not opening window)
**Severity:** CRITICAL

### Investigation Workflow

```mermaid
flowchart TD
    A[Alert Received] --> B{Check Grafana}
    B --> C[Identify Affected Service]
    C --> D{Check Logs in Loki}
    D --> E[Find Error Pattern]
    E --> F{Check Jaeger Traces}
    F --> G[Identify Slow Component]
    G --> H{Database Issue?}
    H -->|Yes| I[Check DB Metrics]
    H -->|No| J[Check API Metrics]
    I --> K[Diagnose & Fix]
    J --> K

    style A fill:#f66,stroke:#333,stroke-width:3px
    style K fill:#9f9,stroke:#333,stroke-width:2px
```

### Step 1: Check Grafana Dashboard

```promql
# Query 1: Overall request rate
rate(http_requests_total[5m])

# Query 2: P99 latency by endpoint
histogram_quantile(0.99,
  sum by (endpoint, le) (
    rate(http_request_duration_seconds_bucket[5m])
  )
) * 1000

# Query 3: Error rate by status code
sum by (status) (
  rate(http_requests_total[5m])
)
```

**Findings:**
```
Request Rate: Normal (50 req/s)
P99 Latency:
  - /requests/day: 523ms ⚠️ (usually 50ms)
  - /requests/week: 1200ms 🚨 (usually 150ms)
  - /health: 15ms ✅
Error Rate:
  - 200: 45/s
  - 409: 5/s
  - 500: 0/s ✅
```

**Analysis:** Week allocation endpoint severely degraded

---

### Step 2: Check Logs in Loki

```logql
# Query: Find errors in last 15 minutes
{job="vacation-api"} |= "ERROR" | json | line_format "{{.timestamp}} {{.message}}"
```

**Log Entries:**
```
2025-12-01 10:28:45 ERROR Database query timeout after 30s
2025-12-01 10:29:12 ERROR Database query timeout after 30s
2025-12-01 10:29:38 ERROR Database query timeout after 30s
...
```

**Analysis:** Database queries timing out

---

### Step 3: Check Jaeger Traces

**Query:** Find slow week allocation requests

**Trace ID:** `abc-def-ghi-jkl`

**Trace Breakdown:**
```
Total Duration: 32.1s

├─ HTTP Request Received          0ms
├─ Idempotency Check              12ms
├─ Begin Transaction              5ms
├─ SELECT slot FOR UPDATE (day 1) 8ms
├─ SELECT slot FOR UPDATE (day 2) 10ms
├─ SELECT slot FOR UPDATE (day 3) 15ms
├─ SELECT slot FOR UPDATE (day 4) 30,000ms  🚨 30 seconds!
│  └─ Lock wait timeout
├─ Transaction Rollback           50ms
└─ Response Sent                  10ms
```

**Analysis:** Day 4 query waiting 30 seconds for lock (timeout)

---

### Step 4: Check Database Metrics

```promql
# Query: Database active queries
pg_stat_activity_count{state="active"}

# Query: Database locks
pg_locks_count
```

**Findings:**
```
Active Queries: 125 (normal: 20-50)
Locks Held: 85 (normal: 10-30)
Lock Waits: 40 (normal: 0-5) 🚨
```

**Analysis:** High lock contention

---

### Step 5: Database Investigation

**SQL Query:** Find blocking queries

```sql
-- Find what's blocking
SELECT
    blocked.pid AS blocked_pid,
    blocked.query AS blocked_query,
    blocking.pid AS blocking_pid,
    blocking.query AS blocking_query,
    NOW() - blocking.query_start AS blocking_duration
FROM pg_stat_activity AS blocked
JOIN pg_locks AS blocked_locks ON blocked.pid = blocked_locks.pid
JOIN pg_locks AS blocking_locks ON blocked_locks.transactionid = blocking_locks.transactionid
JOIN pg_stat_activity AS blocking ON blocking.pid = blocking_locks.pid
WHERE blocked.pid != blocking.pid
  AND NOT blocked_locks.granted
ORDER BY blocking_duration DESC;
```

**Result:**
```
blocked_query                | blocking_query                    | blocking_duration
-----------------------------|-----------------------------------|------------------
SELECT ... FOR UPDATE (day 4)| BEGIN; SELECT FOR UPDATE (day 4)  | 00:15:23  🚨
SELECT ... FOR UPDATE (day 4)| BEGIN; SELECT FOR UPDATE (day 4)  | 00:15:23  🚨
...
```

**Analysis:** Long-running transaction holding locks

---

### Step 6: Root Cause & Resolution

**Root Cause:**
- Application server crashed mid-transaction
- Transaction never committed or rolled back
- PostgreSQL holding locks for 15+ minutes
- All subsequent requests blocked waiting for locks

**Immediate Action:**
```sql
-- Kill blocking transaction
SELECT pg_terminate_backend(12345);  -- blocking PID
```

**Result:**
- Locks released immediately
- Queued requests complete
- P99 latency returns to normal (50ms)
- Alert clears

**Post-Incident:**
- Configure statement_timeout: 30 seconds
- Configure idle_in_transaction_session_timeout: 60 seconds
- Add monitoring for long-running transactions
- Document incident in runbook

---

## UC-TECH03: Handle Database Connection Pool Exhaustion

### Description
API experiencing intermittent 500 errors due to database connection pool exhaustion.

### Scenario
**Symptom:** Random 500 errors: "Cannot acquire database connection"
**Frequency:** 1-2% of requests
**Impact:** User-facing errors

### Investigation

```mermaid
sequenceDiagram
    participant Ops as Tech Ops
    participant Prom as Prometheus
    participant API as Vacation API
    participant DB as DB Pool

    Ops->>Prom: Query connection metrics
    Prom-->>Ops: Active: 100/100<br/>Max connections reached!

    Ops->>API: Check pool config
    API-->>Ops: maxConnections: 100<br/>minConnections: 10

    Ops->>DB: Check PostgreSQL max
    DB-->>Ops: max_connections: 200

    Note over Ops: Pool too small for load
```

**Prometheus Query:**
```promql
# Connection pool utilization over time
100 * database_connections_active / database_connections_max
```

**Graph Shows:**
```
Pool Utilization
100% ████████████████████████████████████
 90% ██████████████████████████░░░░░░░░░░
 80% ████████░░░░░░░░░░░░░░░░░░░░░░░░░░░
     └───────────────────────────────────►
     10:00  10:15  10:30  10:45  11:00
```

**Analysis:** Pool hitting 100% repeatedly

---

### Resolution Options

#### Option 1: Increase Pool Size (Quick Fix)

**Node.js (TypeORM):**
```typescript
// Current config
const dataSource = new DataSource({
  type: 'mysql',
  poolSize: 100,  // Current
  // ... other config
});

// Recommended config
const dataSource = new DataSource({
  type: 'mysql',
  poolSize: 150,  // Increased
  extra: {
    connectionLimit: 150
  }
});
```

**.NET (Npgsql):**
```csharp
// Current connection string
"Host=postgres;...;Maximum Pool Size=100;"

// Recommended connection string
"Host=postgres;...;Maximum Pool Size=150;Minimum Pool Size=20;"
```

**Deploy:**
```bash
# Update environment variable
export DB_POOL_SIZE=150

# Restart API
docker-compose restart api

# Verify
curl http://localhost:3000/health
# Should see: "poolSize": 150
```

---

#### Option 2: Add Connection Pooler (PgBouncer)

**docker-compose.yml:**
```yaml
services:
  pgbouncer:
    image: pgbouncer/pgbouncer:latest
    environment:
      - DATABASES_HOST=postgres
      - DATABASES_PORT=5432
      - DATABASES_USER=app
      - DATABASES_PASSWORD=app
      - DATABASES_DBNAME=vacations
      - POOL_MODE=transaction  # Important for our use case
      - MAX_CLIENT_CONN=1000
      - DEFAULT_POOL_SIZE=25
    ports:
      - "6432:6432"

  api:
    environment:
      # Change API to connect via PgBouncer
      - DATABASE_HOST=pgbouncer
      - DATABASE_PORT=6432
```

**Benefits:**
- API can have 1000 connections
- PgBouncer maintains only 25 connections to PostgreSQL
- Better resource utilization

---

## UC-TECH04: Diagnose Slow Response Times

### Description
API response times gradually increasing over time.

### Scenario
**Timeline:**
- 8:00 AM: P99 = 50ms (normal)
- 12:00 PM: P99 = 150ms (concerning)
- 4:00 PM: P99 = 300ms (unacceptable)

### Investigation

**Prometheus Query:** Response time trend
```promql
histogram_quantile(0.99,
  rate(http_request_duration_seconds_bucket[5m])
) * 1000
```

**Possible Causes:**

#### 1. Memory Leak
```promql
# Check Node.js/. NET memory usage
process_resident_memory_bytes

# Check if increasing over time
rate(process_resident_memory_bytes[1h])
```

**If memory is increasing:**
```bash
# Node.js: Check heap usage
docker exec nodejs-api node -e "console.log(process.memoryUsage())"

# .NET: Check memory
docker stats dotnet-api
```

**Resolution:** Restart API (temporary), investigate memory leak (permanent)

---

#### 2. Database Bloat
```sql
-- Check table bloat
SELECT
    schemaname,
    tablename,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename)) AS size,
    pg_size_pretty(pg_total_relation_size(schemaname||'.'||tablename) - pg_relation_size(schemaname||'.'||tablename)) AS external_size
FROM pg_tables
WHERE schemaname = 'public'
ORDER BY pg_total_relation_size(schemaname||'.'||tablename) DESC;
```

**If bloated:**
```sql
-- Run VACUUM ANALYZE
VACUUM ANALYZE day_slots;
VACUUM ANALYZE audit_events;
```

---

#### 3. Missing Indexes
```sql
-- Find slow queries
SELECT
    query,
    calls,
    mean_exec_time,
    max_exec_time
FROM pg_stat_statements
ORDER BY mean_exec_time DESC
LIMIT 10;
```

**If queries slow:**
```sql
-- Create missing index
CREATE INDEX idx_day_slots_lookup
ON day_slots(period_id, dept_id, day, status)
WHERE status = 'AVAILABLE';
```

---

## UC-TECH05: Handle HELD Slot Cleanup Failure

### Description
Background job that cleans up expired HELD slots has stopped working.

### Detection

**SQL Query:** Find expired HELD slots
```sql
SELECT COUNT(*)
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW();
```

**Expected:** 0 rows
**Actual:** 150 rows 🚨

---

### Manual Cleanup

```sql
-- Check what would be cleaned
SELECT
    id,
    day,
    slot_no,
    employee_id,
    held_until,
    NOW() - held_until AS expired_for
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW()
ORDER BY held_until
LIMIT 10;

-- Clean up expired HELD slots
UPDATE day_slots
SET
    status = 'AVAILABLE',
    employee_id = NULL,
    held_until = NULL
WHERE status = 'HELD'
  AND held_until < NOW();

-- Verify
SELECT COUNT(*) FROM day_slots WHERE status = 'HELD' AND held_until < NOW();
-- Expected: 0
```

---

### Restart Background Job

**Node.js:**
```bash
# Restart API (includes background job)
docker-compose restart nodejs-api

# Check logs
docker logs nodejs-api | grep "HELD slot cleanup"
```

**.NET:**
```bash
# Restart API
docker-compose restart dotnet-api

# Verify background service
docker logs dotnet-api | grep "Hosted Service"
```

---

## Common Runbooks

### Runbook 1: API Not Responding

**Symptoms:** Health check fails, 503 errors

**Steps:**
1. Check if container running: `docker ps | grep api`
2. If not running: `docker-compose up -d api`
3. Check logs: `docker logs api --tail 100`
4. Check database connectivity: `docker exec api nc -zv postgres 5432`
5. If DB down: `docker-compose up -d postgres`

---

### Runbook 2: Database Connection Refused

**Symptoms:** API logs show "Connection refused"

**Steps:**
1. Check PostgreSQL running: `docker ps | grep postgres`
2. Check PostgreSQL logs: `docker logs postgres --tail 50`
3. Check PostgreSQL health: `docker exec postgres pg_isready`
4. If unhealthy: `docker-compose restart postgres`
5. Wait 30s for API to reconnect

---

### Runbook 3: High Memory Usage

**Symptoms:** API container using > 90% memory

**Steps:**
1. Check current usage: `docker stats api --no-stream`
2. Check for memory leak: Review heap dump
3. Temporary fix: Restart API: `docker-compose restart api`
4. Long-term: Investigate memory leak, fix code
5. Monitor: Set up alert for memory > 80%

---

## Operational Best Practices

### ✅ DO:
- Monitor opening window events proactively
- Set up alerts for P99 latency, error rate, connection pool
- Keep runbooks updated and accessible
- Document all incidents
- Test incident response procedures
- Use correlation IDs for debugging

### ❌ DON'T:
- Ignore WARNING alerts (they become CRITICAL)
- Restart services without understanding root cause
- Modify database directly without audit trail
- Skip post-incident reviews
- Ignore gradual performance degradation

---

**Related Documentation:**
- [Observability Overview](../../observability/overview.md)
- [Performance Testing Guide](../../guides/performance-testing.md)
- [Deployment Guide](../../DEPLOYMENT.md)
- [Functional Requirements](../../Functional%20Requirements/REQUIREMENTS.md)
