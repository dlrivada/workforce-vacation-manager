# HR Use Cases - Vacation Allocation System

**User Role:** Human Resources / HR Manager
**Primary Goal:** Investigate allocation integrity and resolve employee disputes
**System:** Vacation Allocation API + Database

---

## Use Case Overview

```mermaid
graph TD
    A[HR Manager] --> B[Investigate Allocation Integrity]
    A --> C[Resolve Employee Dispute]
    A --> D[Audit Trail Review]
    A --> E[System Health Verification]

    B --> F[Query Day Allocations]
    B --> G[Verify Constraints]
    B --> H[Check for Duplicates]

    C --> I[Review Employee Claims]
    C --> J[Examine Audit Logs]
    C --> K[Provide Evidence]

    D --> L[Correlation ID Tracking]
    D --> M[Timeline Reconstruction]

    style F fill:#9cf,stroke:#333,stroke-width:2px
    style J fill:#9cf,stroke:#333,stroke-width:2px
    style L fill:#9cf,stroke:#333,stroke-width:2px
```

---

## Admin/HR API Endpoints

All pilots now include dedicated admin/HR endpoints for investigation and integrity checking:

- **GET `/admin/day-allocations`** - View all allocations for a specific day
- **GET `/admin/check-duplicates`** - Find employees with multiple slots on the same day
- **GET `/admin/audit-trail`** - Query audit events with filtering options
- **GET `/admin/check-constraints`** - Find days violating the 3-slot limit
- **GET `/admin/stats`** - System statistics (utilization, audit event count)

These endpoints provide a REST API interface for the queries shown in the use cases below.

---

## UC-HR01: Investigate Day Allocation Integrity

### Description
HR manager investigates whether vacation allocations for a specific day and department are correct and fair, ensuring no manipulation or system errors occurred.

### Actors
- **Primary:** HR Manager
- **System:** Database (read-only queries)

### Scenario
**Employee Complaint:**
"I tried to book December 25th at 8:05 AM during the opening window, but the system said it was full. However, my colleague claims he got a slot at 8:10 AM. This seems unfair - the slots should have been gone by then!"

### Investigation Steps

```mermaid
sequenceDiagram
    participant HR as HR Manager
    participant DB as Database
    participant Audit as Audit Events

    Note over HR: Employee reports suspected manipulation

    HR->>DB: Query: Show all allocations for Dec 25
    DB-->>HR: 3 allocated slots (EMP001, EMP002, EMP003)

    HR->>DB: Query: When were these allocated?
    DB-->>HR: EMP001: 08:00:01<br/>EMP002: 08:00:03<br/>EMP003: 08:00:05

    HR->>Audit: Query: Show all attempts for Dec 25
    Audit-->>HR: 1,247 attempts total<br/>3 SUCCESS (08:00:01-05)<br/>1,244 CONFLICT (08:00:06+)

    HR->>Audit: Query: Check employee's specific request
    Audit-->>HR: Employee request: 08:05:23<br/>Result: CONFLICT<br/>Reason: All slots allocated

    Note over HR: Evidence shows system worked correctly<br/>Slots filled in first 5 seconds
```

### Query 1: View All Allocations for Specific Day

**Via Admin API Endpoint:**
```bash
curl "http://localhost:3000/admin/day-allocations?day=2025-12-25&deptIdHex=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
```

**Direct SQL Query (alternative):**
```sql
-- Show all allocated slots for December 25, 2025 in Marketing department
SELECT
    day,
    slot_no,
    employee_id,
    status,
    created_at,
    updated_at
FROM day_slots
WHERE day = '2025-12-25'
  AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'  -- Marketing dept
  AND status = 'ALLOCATED'
ORDER BY created_at ASC;
```

**Expected Result:**
```
day         | slot_no | employee_id | status    | created_at
------------|---------|-------------|-----------|----------------------------
2025-12-25  | 1       | EMP001      | ALLOCATED | 2025-10-01 08:00:01.234567
2025-12-25  | 2       | EMP002      | ALLOCATED | 2025-10-01 08:00:03.456789
2025-12-25  | 3       | EMP003      | ALLOCATED | 2025-10-01 08:00:05.123456
```

**Analysis:**
- ✅ Exactly 3 slots allocated (constraint enforced)
- ✅ All allocated in first 5 seconds of opening window
- ✅ Timestamps show sequential allocation (no race conditions)
- ✅ No duplicate employees (each has max 1 slot per day)

---

### Query 2: Verify No Duplicates or Constraint Violations

**Via Admin API Endpoint:**
```bash
curl "http://localhost:3000/admin/check-duplicates?deptIdHex=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
```

**Direct SQL Query (alternative):**
```sql
-- Check for duplicate employee allocations (should return 0 rows)
SELECT
    employee_id,
    day,
    COUNT(*) as slot_count
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day = '2025-12-25'
  AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
GROUP BY employee_id, day
HAVING COUNT(*) > 1;
```

**Expected Result:**
```
(0 rows)  ✅ No duplicates found
```

---

### Query 3: Check for More Than 3 Slots Per Day

**Via Admin API Endpoint:**
```bash
curl "http://localhost:3000/admin/check-constraints?deptIdHex=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
```

**Direct SQL Query (alternative):**
```sql
-- Verify max 3 slots per day constraint (should return 0 rows)
SELECT
    day,
    dept_id,
    COUNT(*) as allocated_slots
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day = '2025-12-25'
GROUP BY day, dept_id
HAVING COUNT(*) > 3;
```

**Expected Result:**
```
(0 rows)  ✅ Constraint enforced
```

---

### Query 4: Examine Audit Trail for Specific Day

**Via Admin API Endpoint:**
```bash
curl "http://localhost:3000/admin/audit-trail?day=2025-12-25&limit=20"
```

**Direct SQL Query (alternative):**
```sql
-- Show all allocation attempts for December 25 (success and failures)
SELECT
    correlation_id,
    event_type,
    employee_id,
    result,
    created_at,
    details->>'slotNo' as slot_no
FROM audit_events
WHERE details->>'day' = '2025-12-25'
  AND details->>'deptId' = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
ORDER BY created_at ASC
LIMIT 20;
```

**Expected Result:**
```
correlation_id | employee_id | result   | created_at              | slot_no
---------------|-------------|----------|-------------------------|--------
corr-001       | EMP001      | SUCCESS  | 2025-10-01 08:00:01.234 | 1
corr-002       | EMP002      | SUCCESS  | 2025-10-01 08:00:03.456 | 2
corr-003       | EMP003      | SUCCESS  | 2025-10-01 08:00:05.123 | 3
corr-004       | EMP004      | CONFLICT | 2025-10-01 08:00:06.789 | NULL
corr-005       | EMP005      | CONFLICT | 2025-10-01 08:00:07.123 | NULL
... (1,242 more CONFLICT results)
```

**Analysis:**
- ✅ First 3 requests succeeded (slots 1, 2, 3)
- ✅ All subsequent requests received CONFLICT
- ✅ No gaps in slot allocation
- ✅ Timeline confirms fair first-come-first-served

---

### Query 5: Find Specific Employee's Request

```sql
-- Locate the complaining employee's specific request
SELECT
    correlation_id,
    event_type,
    employee_id,
    result,
    created_at,
    details
FROM audit_events
WHERE employee_id = 'EMP123'  -- Complaining employee
  AND details->>'day' = '2025-12-25'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
ORDER BY created_at DESC
LIMIT 5;
```

**Expected Result:**
```
correlation_id      | result   | created_at              | details
--------------------|----------|-------------------------|--------------------
corr-156            | CONFLICT | 2025-10-01 08:05:23.456 | {"day":"2025-12-25"...
```

**Analysis:**
- ✅ Employee's request timestamped at 08:05:23
- ✅ Result was CONFLICT (correct - slots filled by 08:00:05)
- ✅ Employee's claim of requesting at 8:05 AM is accurate
- ❌ Employee's assumption that 8:10 AM colleague got slot is incorrect (no such allocation exists)

---

### HR Manager's Conclusion

**Evidence-Based Response to Employee:**

> "Thank you for bringing this to our attention. I've thoroughly investigated the December 25th allocations.
>
> **Findings:**
> - All 3 available slots were allocated between 08:00:01 and 08:00:05 (within first 5 seconds)
> - Your request was received at 08:05:23 (23 seconds after opening)
> - At that time, all slots were already allocated (result: CONFLICT)
> - No allocation occurred at 8:10 AM as your colleague claimed
> - The system correctly enforced the maximum 3 slots per day
> - No evidence of manipulation or system error
>
> **Conclusion:** The system operated fairly. Slots filled extremely quickly due to high demand. I recommend having backup date options ready for future opening windows."

### Postconditions
- ✅ HR manager has complete evidence
- ✅ Employee dispute resolved with data
- ✅ System integrity confirmed
- ✅ Audit trail proves fairness

---

## UC-HR02: Investigate Suspected Manipulation

### Description
HR manager investigates suspicious pattern where one employee appears to have multiple slots on the same day.

### Scenario
**Anonymous Report:**
"Employee EMP999 seems to have two vacation days allocated for December 25th. This violates the one-slot-per-day rule!"

### Investigation Steps

```mermaid
sequenceDiagram
    participant HR as HR Manager
    participant DB as Database

    Note over HR: Anonymous report of duplicate slots

    HR->>DB: Query: Count EMP999 slots for Dec 25
    DB-->>HR: 1 slot found (slot_2)

    HR->>DB: Query: All allocations for Dec 25
    DB-->>HR: 3 slots: EMP001, EMP002, EMP999

    HR->>DB: Query: Check UNIQUE constraint
    DB-->>HR: Constraint active:<br/>(period, dept, employee, day) UNIQUE

    Note over HR: Investigation shows no violation<br/>Anonymous report was incorrect
```

### Query: Verify Employee Slots for Specific Day

```sql
-- Check if employee has multiple slots on same day
SELECT
    employee_id,
    day,
    period_id,
    dept_id,
    COUNT(*) as slot_count,
    ARRAY_AGG(slot_no ORDER BY slot_no) as slot_numbers,
    ARRAY_AGG(id) as slot_ids
FROM day_slots
WHERE employee_id = 'EMP999'
  AND day = '2025-12-25'
  AND status = 'ALLOCATED'
GROUP BY employee_id, day, period_id, dept_id;
```

**Expected Result (if valid):**
```
employee_id | day        | slot_count | slot_numbers | slot_ids
------------|------------|------------|--------------|----------
EMP999      | 2025-12-25 | 1          | {2}          | {42}
```

**Analysis:**
- ✅ Employee has exactly 1 slot (slot_2)
- ✅ No duplicate violation
- ✅ Anonymous report was incorrect

### Query: Check for Any Duplicate Violations Across All Employees

```sql
-- Find ANY employees with duplicate slots (should be impossible due to constraints)
SELECT
    employee_id,
    day,
    dept_id,
    COUNT(*) as duplicate_count
FROM day_slots
WHERE status = 'ALLOCATED'
GROUP BY employee_id, day, dept_id
HAVING COUNT(*) > 1;
```

**Expected Result:**
```
(0 rows)  ✅ Database constraints prevent duplicates
```

### HR Manager's Conclusion

> "I've investigated the report regarding EMP999 and December 25th.
>
> **Findings:**
> - EMP999 has exactly 1 slot allocated (slot #2)
> - No duplicate violations exist
> - Database constraints prevent duplicate allocations
> - System integrity confirmed
>
> **Conclusion:** The anonymous report was incorrect. The system is working as designed."

---

## UC-HR03: Investigate Week Allocation Integrity

### Description
HR manager verifies that week allocations are truly atomic (all 7 days or none).

### Scenario
**System Audit Request:**
"Verify that no partial week allocations exist in the database."

### Query 1: Find Potential Partial Weeks

```sql
-- Find employees with consecutive day allocations that might be incomplete weeks
WITH employee_days AS (
    SELECT
        employee_id,
        period_id,
        dept_id,
        day::date,
        LAG(day::date, 1) OVER (PARTITION BY employee_id, period_id, dept_id ORDER BY day::date) as prev_day,
        LEAD(day::date, 1) OVER (PARTITION BY employee_id, period_id, dept_id ORDER BY day::date) as next_day
    FROM day_slots
    WHERE status = 'ALLOCATED'
)
SELECT
    employee_id,
    COUNT(*) as consecutive_days,
    MIN(day) as start_day,
    MAX(day) as end_day
FROM employee_days
WHERE prev_day = day - INTERVAL '1 day'
   OR next_day = day + INTERVAL '1 day'
GROUP BY employee_id, period_id, dept_id
HAVING COUNT(*) < 7 AND COUNT(*) > 1;
```

**Expected Result:**
```
(0 rows)  ✅ No partial weeks found
```

**OR if weeks exist:**
```
employee_id | consecutive_days | start_day  | end_day
------------|------------------|------------|------------
EMP001      | 7                | 2025-12-01 | 2025-12-07  ✅ Complete week
EMP002      | 7                | 2025-12-08 | 2025-12-14  ✅ Complete week
```

### Query 2: Verify No Orphaned HELD Slots

```sql
-- Check for HELD slots that should have been cleaned up
SELECT
    day,
    slot_no,
    employee_id,
    status,
    held_until,
    created_at,
    NOW() - held_until as expired_for
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW();
```

**Expected Result:**
```
(0 rows)  ✅ No expired HELD slots (cleanup working)
```

**If found:**
```
day        | slot_no | status | held_until          | expired_for
-----------|---------|--------|---------------------|-------------
2025-12-15 | 2       | HELD   | 2025-10-01 10:30:00 | 00:05:23  ❌ Should have been cleaned
```

**Action Required:**
```sql
-- Manual cleanup if automatic cleanup failed
UPDATE day_slots
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
WHERE status = 'HELD' AND held_until < NOW();
```

---

## UC-HR04: Correlation ID Tracking (Advanced Investigation)

### Description
HR manager tracks a specific request through the entire system using correlation ID to understand exact flow and timing.

### Scenario
**Employee Complaint:**
"My request hung for 30 seconds and then timed out. I want to know what happened."

### Investigation Query

```sql
-- Trace complete request lifecycle using correlation ID
SELECT
    correlation_id,
    event_type,
    result,
    created_at,
    details->>'day' as requested_day,
    details->>'slotId' as allocated_slot,
    details->>'error' as error_message,
    created_at - LAG(created_at) OVER (PARTITION BY correlation_id ORDER BY created_at) as time_since_previous
FROM audit_events
WHERE correlation_id = 'corr-timeout-123'
ORDER BY created_at ASC;
```

**Expected Result:**
```
event_type              | result   | created_at              | time_since_previous
------------------------|----------|-------------------------|--------------------
REQUEST_RECEIVED        | -        | 2025-10-01 10:15:00.000 | NULL
IDEMPOTENCY_CHECK       | MISS     | 2025-10-01 10:15:00.010 | 00:00:00.010
DATABASE_LOCK_ACQUIRED  | SUCCESS  | 2025-10-01 10:15:00.050 | 00:00:00.040
SLOT_ALLOCATION         | SUCCESS  | 2025-10-01 10:15:00.100 | 00:00:00.050
AUDIT_WRITTEN           | SUCCESS  | 2025-10-01 10:15:00.120 | 00:00:00.020
TRANSACTION_COMMITTED   | SUCCESS  | 2025-10-01 10:15:00.150 | 00:00:00.030
RESPONSE_SENT           | SUCCESS  | 2025-10-01 10:15:00.160 | 00:00:00.010
```

**Total Time:** 160ms (normal)

**If timeout occurred:**
```
event_type              | result   | created_at              | time_since_previous
------------------------|----------|-------------------------|--------------------
REQUEST_RECEIVED        | -        | 2025-10-01 10:15:00.000 | NULL
IDEMPOTENCY_CHECK       | MISS     | 2025-10-01 10:15:00.010 | 00:00:00.010
DATABASE_LOCK_WAIT      | TIMEOUT  | 2025-10-01 10:15:30.000 | 00:00:30.000  ❌ 30s wait
REQUEST_TIMEOUT         | ERROR    | 2025-10-01 10:15:30.010 | 00:00:00.010
```

**Root Cause:** Database connection pool exhaustion or lock contention

**HR Manager Action:**
- Escalate to Technical Operations
- Provide correlation ID: `corr-timeout-123`
- Request investigation of database performance at 10:15 AM

---

## Common HR Queries Reference

### Daily Allocation Summary

```sql
-- Summary of allocations by day
SELECT
    day,
    dept_id,
    COUNT(*) as allocated_slots,
    ARRAY_AGG(employee_id ORDER BY created_at) as employees,
    MIN(created_at) as first_allocation,
    MAX(created_at) as last_allocation
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day BETWEEN '2025-12-01' AND '2025-12-31'
GROUP BY day, dept_id
ORDER BY day;
```

### Employee Vacation Summary

```sql
-- Show all allocations for specific employee
SELECT
    employee_id,
    day,
    slot_no,
    status,
    created_at
FROM day_slots
WHERE employee_id = 'EMP123'
  AND status = 'ALLOCATED'
ORDER BY day;
```

### Conflict Rate Analysis

```sql
-- Calculate success vs conflict ratio by day
SELECT
    details->>'day' as day,
    COUNT(*) FILTER (WHERE result = 'SUCCESS') as successful,
    COUNT(*) FILTER (WHERE result = 'CONFLICT') as conflicts,
    ROUND(100.0 * COUNT(*) FILTER (WHERE result = 'SUCCESS') / COUNT(*), 2) as success_rate_pct
FROM audit_events
WHERE event_type = 'DAY_ALLOCATION_ATTEMPT'
  AND details->>'day' BETWEEN '2025-12-01' AND '2025-12-31'
GROUP BY details->>'day'
ORDER BY day;
```

---

## HR Dashboard Recommendations

### Key Metrics to Monitor

1. **Daily Allocation Count**
   - Track allocations per day
   - Alert if exceeding 3 per department

2. **Conflict Rate**
   - Monitor success vs conflict ratio
   - High conflict rate indicates high demand

3. **Response Time Trends**
   - Track P95/P99 response times
   - Detect performance degradation

4. **Data Integrity Checks**
   - Automated daily checks for duplicates
   - Automated checks for constraint violations
   - Automated cleanup of expired HELD slots

---

## Best Practices for HR Investigations

### ✅ DO:
- Always check audit trail first
- Use correlation IDs for complete tracing
- Verify database constraints are active
- Document findings with specific timestamps
- Provide evidence-based responses to employees

### ❌ DON'T:
- Trust employee memory of exact times
- Assume system errors without verification
- Manually modify database without audit trail
- Share raw database queries with non-technical staff

---

**Related Documentation:**
- [Functional Requirements](../../Functional%20Requirements/REQUIREMENTS.md)
- [Worker Use Cases](../worker/WORKER_USE_CASES.md)
- [Technical Operations Use Cases](../Tech/TECH_USE_CASES.md)
- [Architecture Overview](../../architecture/OVERVIEW.md)
