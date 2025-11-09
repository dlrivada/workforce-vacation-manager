# ADR-008: Implement Complete Audit Trail

**Status:** ✅ Accepted

**Date:** 2024-10-15

**Deciders:** Architecture Team, Development Team, Compliance Team

**Technical Story:** Pilot-0 had no audit logging, making it impossible to investigate disputes, debug issues, or satisfy compliance requirements.

---

## Context

In Pilot-0, there was **no audit trail whatsoever**:

```typescript
// Pilot-0 approach (FAILED)
async function allocateSlot(slotId: number, employeeId: string) {
  await db.query(
    'UPDATE day_slots SET status = ?, employee_id = ? WHERE id = ?',
    ['ALLOCATED', employeeId, slotId]
  );
  // No logging! Who? When? Why? Unknown!
}
```

**Problem Scenarios:**

**Scenario 1: Employee Dispute**

```
Employee: "I requested Dec 25 at 9:00 AM but didn't get it. Was I too slow, or was the system broken?"
HR: *checks database* "Slot allocated to EMP789 at 9:00:15 AM"
Employee: "But I sent my request at 9:00:03! Where's the proof?"
HR: "We have no logs. Can't investigate."
```

**Scenario 2: Debugging Production Issue**

```
Support: "20 employees reported getting 409 Conflict for Dec 25"
Dev: "Let me check... database shows only 3 allocations. Why did 20 fail?"
Support: "No logs exist. Can't reproduce. Can't debug."
```

**Scenario 3: Compliance Audit**

```
Auditor: "Show me all vacation allocation attempts in December 2024"
Compliance: "We only have current state, not history"
Auditor: "GDPR requires audit trails. You're non-compliant."
```

**Business Impact:**

- **Disputes unsolvable:** No evidence to resolve employee complaints
- **Debugging impossible:** Production issues can't be investigated
- **Compliance violations:** GDPR, SOX, HIPAA all require audit trails
- **Security blindness:** Can't detect malicious manipulation
- **No performance insights:** Can't analyze P99 latency or bottlenecks

**Forces at Play:**

- **Compliance:** Legal requirements for audit trails (GDPR, SOX)
- **Dispute resolution:** HR needs evidence to resolve conflicts
- **Debugging:** Developers need logs to investigate production issues
- **Performance:** Audit logging must not significantly slow requests
- **Storage:** Audit logs grow over time (need retention policy)

---

## Decision

We will implement a **comprehensive audit trail** that logs every allocation attempt with full context and correlation IDs.

### Implementation

**Database Schema:**

```sql
CREATE TABLE audit_events (
    id INT AUTO_INCREMENT PRIMARY KEY,
    correlation_id CHAR(36) NOT NULL,
    event_type VARCHAR(50) NOT NULL,
    employee_id CHAR(36),
    dept_id CHAR(36),
    result ENUM('SUCCESS', 'CONFLICT', 'ERROR') NOT NULL,
    error_message TEXT,
    details JSON,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    INDEX idx_correlation (correlation_id),
    INDEX idx_employee (employee_id, created_at),
    INDEX idx_event_type (event_type, created_at),
    INDEX idx_created (created_at)
);
```

**Node.js (TypeORM):**

```typescript
@Injectable()
export class AuditService {
  async logAllocationAttempt(
    correlationId: string,
    eventType: string,
    employeeId: string,
    deptId: string,
    result: 'SUCCESS' | 'CONFLICT' | 'ERROR',
    details: Record<string, any>,
    errorMessage?: string,
  ) {
    await this.repository.save({
      correlationId,
      eventType,
      employeeId,
      deptId,
      result,
      details,
      errorMessage,
      createdAt: new Date(),
    });
  }
}

// Usage in controller
@Post('/requests/day')
async requestDay(
  @Headers('x-correlation-id') correlationId: string,
  @Body() dto: DayRequestDto,
) {
  const startTime = Date.now();

  try {
    const slot = await this.allocationService.allocateDay(dto);

    // Log success
    await this.auditService.logAllocationAttempt(
      correlationId,
      'DAY_ALLOCATION_ATTEMPT',
      dto.employeeId,
      dto.deptId,
      'SUCCESS',
      {
        day: dto.day,
        slotId: slot.id,
        slotNo: slot.slotNo,
        durationMs: Date.now() - startTime,
      },
    );

    return { slotId: slot.id };
  } catch (error) {
    // Log failure
    await this.auditService.logAllocationAttempt(
      correlationId,
      'DAY_ALLOCATION_ATTEMPT',
      dto.employeeId,
      dto.deptId,
      error instanceof ConflictException ? 'CONFLICT' : 'ERROR',
      {
        day: dto.day,
        durationMs: Date.now() - startTime,
      },
      error.message,
    );

    throw error;
  }
}
```

**.NET (Dapper):**

```csharp
public class AuditService
{
    public async Task LogAllocationAttemptAsync(
        string correlationId,
        string eventType,
        string employeeId,
        string deptId,
        string result,
        object details,
        string errorMessage = null)
    {
        using var connection = _dbFactory.CreateConnection();

        await connection.ExecuteAsync(
            @"INSERT INTO audit_events
              (correlation_id, event_type, employee_id, dept_id, result, details, error_message)
              VALUES (@correlationId, @eventType, @employeeId, @deptId, @result, @details, @errorMessage)",
            new
            {
                correlationId,
                eventType,
                employeeId,
                deptId,
                result,
                details = JsonSerializer.Serialize(details),
                errorMessage
            }
        );
    }
}

// Usage in controller
[HttpPost("requests/day")]
public async Task<IActionResult> RequestDay(
    [FromHeader(Name = "X-Correlation-Id")] string correlationId,
    [FromBody] DayRequestDto dto)
{
    var startTime = DateTime.UtcNow;

    try
    {
        var slot = await _allocationService.AllocateDayAsync(dto);

        await _auditService.LogAllocationAttemptAsync(
            correlationId,
            "DAY_ALLOCATION_ATTEMPT",
            dto.EmployeeId,
            dto.DeptId,
            "SUCCESS",
            new { day = dto.Day, slotId = slot.Id, slotNo = slot.SlotNo, durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds }
        );

        return Ok(new { slotId = slot.Id });
    }
    catch (ConflictException ex)
    {
        await _auditService.LogAllocationAttemptAsync(
            correlationId,
            "DAY_ALLOCATION_ATTEMPT",
            dto.EmployeeId,
            dto.DeptId,
            "CONFLICT",
            new { day = dto.Day, durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds },
            ex.Message
        );

        return Conflict(new { error = ex.Message });
    }
}
```

### Event Types

| Event Type | Description | Logged When |
|------------|-------------|-------------|
| `DAY_ALLOCATION_ATTEMPT` | Single day request | Every POST /requests/day |
| `WEEK_ALLOCATION_ATTEMPT` | Full week request | Every POST /requests/week |
| `IDEMPOTENT_RETRY` | Duplicate request detected | Idempotency key found in cache |
| `SLOT_RELEASED` | Manual slot release by HR | HR admin releases allocation |
| `HELD_SLOT_TIMEOUT` | HELD slot auto-reverted | Background cleanup job |

### Audit Query Examples

**Query 1: Find all attempts for a specific day**

```sql
SELECT
    correlation_id,
    employee_id,
    result,
    details->>'$.slotId' as slot_id,
    created_at
FROM audit_events
WHERE event_type = 'DAY_ALLOCATION_ATTEMPT'
  AND details->>'$.day' = '2025-12-25'
ORDER BY created_at ASC;
```

**Query 2: Investigate why employee failed**

```sql
SELECT
    correlation_id,
    event_type,
    result,
    error_message,
    details,
    created_at
FROM audit_events
WHERE employee_id = 'EMP001'
  AND details->>'$.day' = '2025-12-25'
ORDER BY created_at ASC;
```

**Query 3: Performance analysis (P99 latency)**

```sql
SELECT
    event_type,
    result,
    PERCENTILE_CONT(0.99) WITHIN GROUP (ORDER BY details->>'$.durationMs') as p99_ms,
    AVG(details->>'$.durationMs') as avg_ms,
    COUNT(*) as total_requests
FROM audit_events
WHERE created_at >= NOW() - INTERVAL 1 DAY
GROUP BY event_type, result;
```

### Correlation Flow

```mermaid
sequenceDiagram
    participant C as Client
    participant API as API Server
    participant DB as Database
    participant Audit as Audit Log

    Note over C: Generate correlation ID
    C->>API: POST /requests/day<br/>X-Correlation-Id: abc-123

    activate API
    Note over API: Start timer

    API->>DB: BEGIN TRANSACTION
    API->>DB: SELECT FOR UPDATE SKIP LOCKED

    alt Slot available
        DB-->>API: slot_5
        API->>DB: UPDATE slot_5
        API->>Audit: Log SUCCESS<br/>correlation_id=abc-123<br/>slotId=5, durationMs=23
        API->>DB: COMMIT
        API-->>C: 200 OK {slotId: 5}
    else No slot
        DB-->>API: No rows
        API->>Audit: Log CONFLICT<br/>correlation_id=abc-123<br/>durationMs=15
        API->>DB: ROLLBACK
        API-->>C: 409 Conflict
    end

    deactivate API

    Note over C,Audit: Full audit trail with timing<br/>Can trace request end-to-end
```

---

## Consequences

### Positive Consequences

- ✅ **Dispute Resolution:** HR can prove exactly what happened and when
- ✅ **Debugging:** Developers can investigate production issues with full context
- ✅ **Compliance:** Satisfies GDPR, SOX, HIPAA audit requirements
- ✅ **Performance Insights:** Can analyze P99 latency, bottlenecks, failure rates
- ✅ **Security:** Can detect suspicious patterns (brute force, manipulation)
- ✅ **Correlation:** End-to-end tracing with correlation IDs

### Negative Consequences

- ⚠️ **Storage Growth:** Audit logs grow ~200 bytes per request
  - **Mitigation:** Retention policy (archive after 1 year, delete after 7 years)
  - 20,000 requests/day × 365 days × 200 bytes = ~1.5 GB/year (manageable)
- ⚠️ **Write Overhead:** Additional INSERT per request
  - **Mitigation:** Async logging (fire-and-forget), indexed by created_at
  - Measured impact: < 2ms added latency
- ⚠️ **Privacy Concerns:** Logs contain employee IDs
  - **Mitigation:** Access controls, encryption at rest, anonymization for analytics

### Neutral Consequences

- 📊 **Performance Impact:** Measured in tests:
  - Audit logging adds 1-2ms per request (< 5% of total latency)
  - Async logging can reduce to < 1ms
- 📊 **Query Performance:** Properly indexed audit table supports fast queries
  - Query 1 (find day attempts): ~10ms for 1000 records
  - Query 2 (employee history): ~5ms with employee_id index

---

## Alternatives Considered

### Alternative 1: Application Logging Only (stdout/files)

**Approach:**

```typescript
console.log(`Allocation attempt: employeeId=${employeeId}, day=${day}, result=SUCCESS`);
```

**Pros:**

- Simple, no database changes
- Standard logging infrastructure (ELK, Splunk)

**Cons:**

- Logs not queryable with SQL (harder for HR)
- No structured data (parsing required)
- Hard to correlate with database state
- Logs may be lost (log rotation, disk full)
- No transactional guarantees (log might succeed even if DB fails)

**Why rejected:** HR and compliance teams need structured, queryable data. Database-backed audit trail ensures consistency.

---

### Alternative 2: Database Triggers

**Approach:**

```sql
CREATE TRIGGER audit_allocations
AFTER UPDATE ON day_slots
FOR EACH ROW
BEGIN
  INSERT INTO audit_events (event_type, employee_id, details)
  VALUES ('ALLOCATION', NEW.employee_id, JSON_OBJECT('slotId', NEW.id));
END;
```

**Pros:**

- Automatic (can't forget to log)
- Always consistent with database state

**Cons:**

- Can't log failures (trigger only fires on successful UPDATE)
- Can't log request context (HTTP headers, correlation IDs, timing)
- Can't log idempotent retries (no UPDATE happens)
- Database-specific syntax (not portable)
- Performance impact on every write

**Why rejected:** Triggers only capture successes, not failures. We need full context including conflicts and errors.

---

### Alternative 3: Event Sourcing

**Approach:**

```typescript
// Store all events, derive current state
events.append({ type: 'SLOT_RESERVED', slotId: 5, employeeId: 'EMP001' });
events.append({ type: 'SLOT_ALLOCATED', slotId: 5, employeeId: 'EMP001' });

// Rebuild state from events
const currentState = events.reduce(applyEvent, initialState);
```

**Pros:**

- Perfect audit trail (immutable event log)
- Time travel (rebuild state at any point)
- Event replay for testing

**Cons:**

- Fundamental architecture change (requires rewrite)
- Complex query patterns (need projections)
- Storage overhead (every state change stored)
- Performance implications (event replay can be slow)
- Overkill for this use case

**Why rejected:** Event sourcing is powerful but over-engineered for vacation allocations. Audit table achieves same audit goals with simpler implementation.

---

### Alternative 4: Blockchain/Immutable Ledger

**Approach:**

```typescript
await blockchain.append({
  type: 'ALLOCATION',
  employeeId: 'EMP001',
  slotId: 5,
  timestamp: Date.now(),
  signature: sign(data, privateKey),
});
```

**Pros:**

- Tamper-proof audit trail
- Cryptographic verification

**Cons:**

- Massive overkill for internal system
- Performance overhead (consensus, signing)
- Complexity (key management, nodes)
- Storage overhead (full blockchain)
- No proven benefit over database audit table

**Why rejected:** Blockchain provides no real benefit for internal vacation system. Database audit table with access controls is sufficient.

---

## Implementation Notes

### Correlation ID Generation

**Client-side (recommended):**

```typescript
// Browser/mobile app
const correlationId = `web-${Date.now()}-${uuid.v4()}`;

fetch('/requests/day', {
  headers: {
    'X-Correlation-Id': correlationId,
  },
});
```

**Server-side (fallback):**

```typescript
// Express middleware
app.use((req, res, next) => {
  req.correlationId = req.headers['x-correlation-id'] || uuid.v4();
  res.setHeader('X-Correlation-Id', req.correlationId);
  next();
});
```

### Retention Policy

**Hot storage (database):** 1 year

- Fast queries for HR and debugging
- Indexed for performance

**Archive (S3/blob storage):** 1-7 years

- Compliance requirements
- Compressed, partitioned by month

**Deletion:** After 7 years

- GDPR right to erasure
- Storage cost optimization

**MySQL Archive Job:**

```sql
-- Archive to file, then delete
SELECT * INTO OUTFILE '/backup/audit_2024.csv'
FROM audit_events
WHERE created_at < DATE_SUB(NOW(), INTERVAL 1 YEAR);

DELETE FROM audit_events
WHERE created_at < DATE_SUB(NOW(), INTERVAL 1 YEAR);
```

### Privacy and Access Control

**Encrypt sensitive fields:**

```typescript
await this.repository.save({
  ...auditEvent,
  employeeId: encrypt(employeeId, encryptionKey), // AES-256
});
```

**Access control:**

```sql
-- Grant read access only to HR and compliance
GRANT SELECT ON audit_events TO hr_role, compliance_role;

-- Developers get redacted view
CREATE VIEW audit_events_redacted AS
SELECT
  correlation_id,
  event_type,
  LEFT(employee_id, 3) || '***' as employee_id, -- Partial redaction
  result,
  error_message,
  details,
  created_at
FROM audit_events;

GRANT SELECT ON audit_events_redacted TO developer_role;
```

### Async Logging (Performance Optimization)

**Fire-and-forget (Node.js):**

```typescript
// Don't await audit logging
this.auditService.logAllocationAttempt(...).catch(err => {
  this.logger.error('Audit logging failed', err);
});

// Main response continues immediately
return { slotId: slot.id };
```

**Background queue (high-volume):**

```typescript
// Push to Redis queue
await queue.add('audit', {
  correlationId,
  eventType,
  employeeId,
  ...
});

// Worker process drains queue
worker.process('audit', async (job) => {
  await db.insert('audit_events', job.data);
});
```

### Common Pitfalls Avoided

1. ❌ Don't log only successes (need failures too)
   - **Fix:** Log every attempt (SUCCESS, CONFLICT, ERROR)

2. ❌ Don't forget correlation IDs
   - **Fix:** Require X-Correlation-Id header, generate if missing

3. ❌ Don't log PII without encryption
   - **Fix:** Encrypt employee IDs, redact for developer views

4. ❌ Don't ignore audit logging failures
   - **Fix:** Log audit failures to separate error log, monitor with alerts

---

## Validation Results

### Test: Audit Trail Completeness

**Setup:**

```bash
# 100 employees request Dec 25 (only 3 slots available)
seq 1 100 | xargs -P 100 -I {} curl -X POST http://localhost:3000/requests/day \
  -H "X-Correlation-Id: test-{}" \
  -H "Idempotency-Key: audit-test-{}" \
  -d '{"day": "2025-12-25", "employeeId": "EMP{}", ...}'
```

**Results:**

```sql
SELECT result, COUNT(*) FROM audit_events
WHERE details->>'$.day' = '2025-12-25'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
GROUP BY result;
```

| Result | Count | Expected |
|--------|-------|----------|
| SUCCESS | 3 | ✅ 3 (exactly 3 slots) |
| CONFLICT | 97 | ✅ 97 (losers) |
| ERROR | 0 | ✅ 0 (no errors) |

- ✅ 100% coverage: Every request logged
- ✅ Correlation IDs: All unique (test-1, test-2, ...)
- ✅ Timing data: All records have durationMs
- ✅ Query performance: 100 records retrieved in 8ms

**Pilot-0 (for comparison):**

- ❌ Audit records: 0
- ❌ Can't investigate disputes
- ❌ Can't debug production issues

---

## Related Decisions

- [ADR-005](005-use-pessimistic-locking.md) - Audit trail records lock outcomes
- [ADR-006](006-implement-idempotency-pattern.md) - Audit trail includes idempotency key
- [ADR-007](007-two-phase-commit-for-weeks.md) - Audit trail tracks HELD → ALLOCATED transitions
- [ADR-002](002-observability-stack.md) - Audit trail integrates with Prometheus/Grafana

---

## References

- [GDPR Audit Trail Requirements](https://gdpr-info.eu/art-30-gdpr/)
- [SOX Compliance: Audit Logging](https://www.imperva.com/learn/data-security/sox-compliance/)
- [Correlation IDs Best Practices](https://www.rapid7.com/blog/post/2016/12/23/the-value-of-correlation-ids/)
- [Pilot-0 Problems Analysis](../architecture/PILOT0_PROBLEMS.md#problem-4-no-audit-trail)
