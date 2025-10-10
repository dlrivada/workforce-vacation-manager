# ADR-001: Use Pessimistic Locking for Concurrency Control

**Status:** ✅ Accepted

**Date:** 2025-10-01

**Deciders:** Architecture Team, Development Team

**Technical Story:** Pilot-0 suffered from race conditions causing data loss and duplicate allocations when multiple employees requested the same vacation slot simultaneously.

---

## Context

In Pilot-0, the vacation allocation system used optimistic concurrency control (read-check-write pattern):

```sql
-- Pilot-0 approach (FAILED)
BEGIN;
  SELECT id FROM day_slots WHERE day = '2025-12-25' AND status = 'AVAILABLE';
  -- Check in application code if slot exists
  UPDATE day_slots SET status = 'ALLOCATED', employee_id = 'EMP001' WHERE id = 42;
COMMIT;
```

**Problem:** When 100 employees requested the last slot simultaneously:
- All 100 SELECT queries returned the same slot (id=42)
- All 100 UPDATE queries executed
- Last write wins - 99 employees silently lost their allocations
- Database showed only 1 allocation, but 100 employees received success responses

**Business Impact:**
- Silent data loss
- Employee complaints and disputes
- HR unable to determine who actually got the slot
- No audit trail of what went wrong

**Forces at Play:**
- **High concurrency:** 1000+ employees request simultaneously during opening window
- **Data integrity:** MUST prevent duplicate allocations
- **Performance:** Must handle 200+ req/s with acceptable latency
- **Simplicity:** Solution must be understandable and maintainable

---

## Decision

We will use **pessimistic locking with `FOR UPDATE SKIP LOCKED`** for all allocation operations.

### Implementation

**Node.js (TypeORM + MySQL):**
```typescript
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day', { day })
  .andWhere('status = :status', { status: 'AVAILABLE' })
  .orderBy('slot_no', 'ASC')
  .setLock('pessimistic_write_or_fail')  // FOR UPDATE SKIP LOCKED
  .limit(1)
  .getOne();

if (!slot) {
  throw new ConflictException('No available slots');
}

slot.status = 'ALLOCATED';
slot.employeeId = employeeId;
await queryRunner.manager.save(slot);
```

**.NET (Dapper + PostgreSQL):**
```csharp
var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE day = @day AND status = 'AVAILABLE'
      ORDER BY slot_no
      LIMIT 1
      FOR UPDATE SKIP LOCKED",
    new { day },
    transaction
);

if (slotId == null)
{
    throw new ConflictException("No available slots");
}

await connection.ExecuteAsync(
    @"UPDATE day_slots
      SET status = 'ALLOCATED', employee_id = @employeeId
      WHERE id = @slotId",
    new { slotId, employeeId },
    transaction
);
```

### Key Mechanism

```mermaid
sequenceDiagram
    participant E1 as Employee 1
    participant E2 as Employee 2
    participant DB as Database

    Note over E1,E2: Both request last slot simultaneously

    E1->>DB: BEGIN; SELECT FOR UPDATE SKIP LOCKED
    activate DB
    DB-->>E1: Lock acquired, slot_3 returned

    E2->>DB: BEGIN; SELECT FOR UPDATE SKIP LOCKED
    Note over DB: slot_3 locked by E1, skip it
    DB-->>E2: No unlocked slots available

    E1->>DB: UPDATE slot_3; COMMIT
    deactivate DB
    DB-->>E1: Success

    E2->>DB: ROLLBACK
    DB-->>E2: 409 Conflict

    Note over E1,E2: Clear outcome: 1 success, 1 conflict
```

---

## Consequences

### Positive Consequences

- ✅ **Eliminates Race Conditions:** Physically impossible for two transactions to acquire the same slot
- ✅ **Data Integrity Guaranteed:** Database ensures only one winner per slot
- ✅ **Clear Error Responses:** Losers immediately get 409 Conflict (not silent failure)
- ✅ **Audit Trail Accuracy:** Exactly matches reality (no phantom allocations)
- ✅ **Simple to Reason About:** Lock → Modify → Unlock pattern is well understood
- ✅ **Database-Level Guarantee:** Doesn't rely on application logic correctness

### Negative Consequences

- ⚠️ **Potential Contention:** Under extreme load, many requests may wait for locks
  - **Mitigation:** `SKIP LOCKED` prevents blocking - losers fail fast
- ⚠️ **Database Support Required:** Not all databases support `FOR UPDATE SKIP LOCKED`
  - **Mitigation:** Both MySQL 8.0+ and PostgreSQL 9.5+ support it (our targets)
- ⚠️ **Transaction Required:** Must wrap in explicit transaction
  - **Mitigation:** Already using transactions for atomicity

### Neutral Consequences

- 📊 **Performance Impact:** Measured in tests:
  - P99 latency: 47.9ms (Node.js), 1ms (.NET) - well within acceptable limits
  - Throughput: 200 req/s sustained without errors
- 📊 **Lock Contention Minimal:** `SKIP LOCKED` means requests don't block each other

---

## Alternatives Considered

### Alternative 1: Optimistic Locking (Version Numbers)

**Approach:**
```sql
UPDATE day_slots
SET status = 'ALLOCATED', employee_id = 'EMP001', version = version + 1
WHERE id = 42 AND version = 5;
-- Check affected rows, retry if 0
```

**Pros:**
- Lower lock contention
- Better for low-conflict scenarios
- Works with any database

**Cons:**
- Requires retry logic in application
- Under high contention, many retries = poor performance
- Complex error handling (when to give up?)
- Race condition still exists, just handled differently

**Why rejected:** During opening window, we KNOW there will be extreme contention (1000+ employees for 3 slots). Optimistic locking would cause excessive retries and complexity.

---

### Alternative 2: Serializable Transaction Isolation

**Approach:**
```sql
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
BEGIN;
  SELECT ... WHERE status = 'AVAILABLE';
  UPDATE ... SET status = 'ALLOCATED';
COMMIT;
```

**Pros:**
- Guarantees serializable execution
- No explicit locking in queries

**Cons:**
- Highest isolation level = most restrictive
- Performance impact significant
- More transaction aborts/retries needed
- Overkill for our use case

**Why rejected:** Too heavyweight. We only need to prevent concurrent access to the same slot, not serialize all transactions.

---

### Alternative 3: Application-Level Semaphore

**Approach:**
```typescript
const semaphore = new Semaphore(1); // One at a time
await semaphore.acquire();
try {
  // Allocate slot
} finally {
  semaphore.release();
}
```

**Pros:**
- Works with any database
- Application-controlled

**Cons:**
- Only works for single application instance (not scalable)
- Doesn't work with multiple API instances
- Lost locks if application crashes
- Doesn't leverage database ACID guarantees

**Why rejected:** Not suitable for distributed system. We run multiple API instances.

---

### Alternative 4: Distributed Lock (Redis)

**Approach:**
```typescript
const lock = await redis.lock('slot-allocation', 1000);
try {
  // Allocate slot
} finally {
  await lock.unlock();
}
```

**Pros:**
- Works across multiple application instances
- Fine-grained control

**Cons:**
- Additional infrastructure dependency (Redis)
- More complex failure modes (lock service down)
- Slower than database-level locking
- Still need database transaction for atomicity
- Two-phase commit complexity

**Why rejected:** Adds complexity and dependency without clear benefit. Database already provides the locking we need.

---

## Implementation Notes

### MySQL Specifics

- MySQL 8.0+ supports `FOR UPDATE SKIP LOCKED`
- TypeORM: Use `setLock('pessimistic_write_or_fail')`
- Requires InnoDB engine (default in MySQL 8.0)

### PostgreSQL Specifics

- PostgreSQL 9.5+ supports `FOR UPDATE SKIP LOCKED`
- Use `NOWAIT` instead of `SKIP LOCKED` if you want immediate error (we don't)
- Works with any transaction isolation level

### Common Pitfalls Avoided

1. ❌ Don't use `FOR UPDATE` without `SKIP LOCKED`
   - Causes requests to block waiting for lock
   - Can lead to deadlocks

2. ❌ Don't forget transaction
   - Lock released immediately without transaction
   - Race condition returns

3. ❌ Don't lock more rows than needed
   - Use `LIMIT 1` to minimize lock scope
   - Improves concurrency

---

## Validation Results

### Test: 100 Concurrent Requests for Last Slot

**Setup:**
```bash
seq 1 100 | xargs -P 100 -I {} curl -X POST http://localhost:3000/requests/day \
  -H "Idempotency-Key: test-{}" \
  -d '{"day":"2025-12-25",...}'
```

**Results:**
- ✅ HTTP 200: 1 request (exactly one winner)
- ✅ HTTP 409: 99 requests (clear failures)
- ✅ HTTP 500: 0 requests (no errors)
- ✅ Database: Exactly 1 allocation
- ✅ Audit trail: 100 events (1 SUCCESS, 99 CONFLICT)

**Pilot-0 (for comparison):**
- ❌ HTTP 200: 100 requests (all thought they succeeded)
- ❌ Database: 1 allocation (99 lost)
- ❌ Audit trail: None

---

## Related Decisions

- [ADR-002](002-implement-idempotency-pattern.md) - Idempotency for safe retries
- [ADR-003](003-two-phase-commit-for-weeks.md) - Two-phase commit uses same locking
- [ADR-004](004-complete-audit-trail.md) - Audit trail records lock outcomes

---

## References

- [PostgreSQL Documentation: Row Locking](https://www.postgresql.org/docs/current/explicit-locking.html#LOCKING-ROWS)
- [MySQL Documentation: Locking Reads](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [SKIP LOCKED and FOR UPDATE Research](https://www.2ndquadrant.com/en/blog/what-is-select-skip-locked-for-in-postgresql-9-5/)
- [Pilot-0 Problems Analysis](../architecture/PILOT0_PROBLEMS.md#problem-1-race-conditions)
