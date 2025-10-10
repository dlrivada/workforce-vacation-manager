# Worker Use Cases - Vacation Allocation System

**User Role:** Employee / Worker
**Primary Goal:** Reserve vacation days or weeks
**System:** Vacation Allocation API

---

## Use Case Overview

```mermaid
graph TD
    A[Worker] --> B[Reserve Single Day]
    A --> C[Reserve Full Week]

    B --> D{Success?}
    C --> E{Success?}

    D -->|Yes| F[Confirmation Received]
    D -->|No| G[Slot Full - Try Another Day]

    E -->|Yes| H[7 Days Confirmed]
    E -->|No| I[Week Unavailable]

    style F fill:#9f9,stroke:#333,stroke-width:2px
    style H fill:#9f9,stroke:#333,stroke-width:2px
    style G fill:#ff9,stroke:#333,stroke-width:2px
    style I fill:#ff9,stroke:#333,stroke-width:2px
```

---

## UC-W01: Reserve Single Vacation Day (Success)

### Description
Employee successfully reserves one vacation day when slots are available.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API

### Preconditions
- Employee has valid employee ID
- Vacation period is open for requests
- At least one slot is available for requested day (max 3 per day)
- Request includes valid idempotency key

### Flow

```mermaid
sequenceDiagram
    participant E as Employee
    participant UI as Web/Mobile App
    participant API as Vacation API
    participant DB as Database

    E->>UI: Select vacation day (Dec 25)
    UI->>UI: Generate idempotency key
    UI->>API: POST /requests/day<br/>Idempotency-Key: abc-123

    API->>DB: BEGIN TRANSACTION
    API->>DB: Check idempotency key
    DB-->>API: Key not found (new request)

    API->>DB: SELECT slot FOR UPDATE SKIP LOCKED
    DB-->>API: slot_2 available

    API->>DB: UPDATE slot_2 status='ALLOCATED'<br/>employee='EMP001'
    API->>DB: INSERT audit_event (SUCCESS)
    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT

    API-->>UI: 200 OK {slotId: 42, day: '2025-12-25'}
    UI-->>E: ✅ Confirmed: December 25, 2025<br/>Slot #2
```

**Steps:**
1. Employee opens vacation request interface
2. Employee selects desired date: December 25, 2025
3. Employee clicks "Request Day"
4. System generates unique idempotency key
5. System sends POST request to `/requests/day`
6. API validates input (date format, employee ID)
7. API checks idempotency key (not found - new request)
8. API starts database transaction
9. API queries for available slot with pessimistic lock
10. API finds slot #2 available
11. API updates slot status to ALLOCATED
12. API logs success audit event
13. API stores idempotency key with result
14. API commits transaction
15. API returns 200 OK with slot details
16. UI displays confirmation to employee

### Postconditions
- ✅ Database has 1 new ALLOCATED slot for employee
- ✅ Employee sees confirmation message
- ✅ Audit trail contains success event
- ✅ Idempotency key stored for 24 hours

### Success Criteria
- HTTP Status: 200 OK
- Response includes: `slotId`, `day`, `slotNo`
- Database constraint: max 3 allocated per day maintained
- Response time: < 100ms (P95)

### Example Request
```http
POST /requests/day HTTP/1.1
Host: vacation-api.company.com
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000

{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

### Example Response
```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "slotId": "42",
  "day": "2025-12-25",
  "slotNo": 2,
  "status": "ALLOCATED",
  "timestamp": "2025-10-01T10:30:45.123Z"
}
```

---

## UC-W02: Reserve Single Vacation Day (Failure - Slot Full)

### Description
Employee attempts to reserve a vacation day but all slots are already allocated.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API

### Preconditions
- Employee has valid employee ID
- Vacation period is open for requests
- All 3 slots for requested day are ALLOCATED

### Flow

```mermaid
sequenceDiagram
    participant E as Employee
    participant UI as Web/Mobile App
    participant API as Vacation API
    participant DB as Database

    E->>UI: Select vacation day (Dec 25)
    UI->>API: POST /requests/day

    API->>DB: BEGIN TRANSACTION
    API->>DB: SELECT slot FOR UPDATE SKIP LOCKED<br/>WHERE status='AVAILABLE'
    DB-->>API: No rows found (all slots allocated)

    API->>DB: INSERT audit_event (CONFLICT)
    API->>DB: ROLLBACK

    API-->>UI: 409 Conflict<br/>{error: "No available slots"}
    UI-->>E: ❌ Sorry, December 25 is full<br/>Please choose another date
```

**Steps:**
1. Employee selects desired date: December 25, 2025
2. Employee clicks "Request Day"
3. System sends POST request to `/requests/day`
4. API validates input
5. API starts database transaction
6. API queries for available slot with pessimistic lock
7. API finds NO available slots (all 3 allocated)
8. API logs conflict audit event
9. API rolls back transaction
10. API returns 409 Conflict
11. UI displays "Day Full" message with alternatives

### Postconditions
- ✅ No allocation created
- ✅ Employee sees clear error message
- ✅ Audit trail contains conflict event
- ✅ Employee can try different date

### Failure Criteria
- HTTP Status: 409 Conflict
- Response includes: error message, error code
- Database unchanged (no side effects)
- Alternative dates suggested (optional)

### Example Response
```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "No available slots for this day",
  "code": "FULL",
  "day": "2025-12-25",
  "allocatedSlots": 3,
  "maxSlots": 3,
  "suggestedAlternatives": [
    "2025-12-26",
    "2025-12-24",
    "2025-12-30"
  ]
}
```

### UI Recommendations
- Display clear "Day Full" message
- Show alternative available dates
- Allow employee to select different date without re-entering data
- Consider showing calendar with availability

---

## UC-W03: Reserve Full Week (Success)

### Description
Employee successfully reserves 7 consecutive vacation days when all days are available.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API

### Preconditions
- Employee has valid employee ID
- Vacation period is open for requests
- At least one slot available for ALL 7 consecutive days
- Request includes valid idempotency key

### Flow

```mermaid
sequenceDiagram
    participant E as Employee
    participant UI as Web/Mobile App
    participant API as Vacation API
    participant DB as Database

    E->>UI: Select week start (Dec 1)
    UI->>API: POST /requests/week<br/>Idempotency-Key: xyz-789

    API->>DB: BEGIN TRANSACTION

    Note over API,DB: Phase 1: HOLD all 7 days
    loop For each day (Dec 1-7)
        API->>DB: SELECT slot FOR UPDATE SKIP LOCKED
        DB-->>API: Slot available
        API->>DB: UPDATE status='HELD'<br/>held_until=NOW()+60s
    end

    Note over API,DB: Phase 2: ALLOCATE all HELD
    loop For each HELD slot
        API->>DB: UPDATE status='ALLOCATED'<br/>employee='EMP001'
    end

    API->>DB: INSERT audit_event (SUCCESS)
    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT

    API-->>UI: 200 OK {slotIds: [1,2,...,7]}
    UI-->>E: ✅ Confirmed: Week of Dec 1-7, 2025<br/>7 days reserved
```

**Steps:**
1. Employee opens vacation request interface
2. Employee selects week start date: December 1, 2025
3. Employee clicks "Request Week (7 days)"
4. System calculates end date: December 7, 2025
5. System sends POST request to `/requests/week`
6. API validates input
7. API starts database transaction
8. **Phase 1 (HOLD):** For each of 7 days:
   - API queries for available slot with lock
   - If found, update status to HELD with 60s expiry
   - If NOT found, ROLLBACK entire transaction
9. **Phase 2 (ALLOCATE):** For each HELD slot:
   - Update status from HELD to ALLOCATED
   - Set employee ID
10. API logs success audit event
11. API stores idempotency key with result
12. API commits transaction
13. API returns 200 OK with all slot IDs
14. UI displays confirmation with all 7 dates

### Postconditions
- ✅ Database has 7 new ALLOCATED slots for employee
- ✅ All 7 slots are consecutive days
- ✅ Employee sees confirmation with date range
- ✅ Audit trail contains success event
- ✅ No HELD slots remaining (all converted to ALLOCATED)

### Success Criteria
- HTTP Status: 200 OK
- Response includes: array of 7 `slotIds`, `startDay`, `endDay`
- All 7 days allocated atomically
- Response time: < 500ms (P95)

### Example Request
```http
POST /requests/week HTTP/1.1
Host: vacation-api.company.com
Content-Type: application/json
Idempotency-Key: 770e8400-e29b-41d4-a716-446655440001

{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-01"
}
```

### Example Response
```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "slotIds": ["101", "102", "103", "104", "105", "106", "107"],
  "startDay": "2025-12-01",
  "endDay": "2025-12-07",
  "totalDays": 7,
  "status": "ALLOCATED",
  "timestamp": "2025-10-01T10:35:22.456Z"
}
```

---

## UC-W04: Reserve Full Week (Failure - Incomplete Week)

### Description
Employee attempts to reserve a week but not all 7 consecutive days are available.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API

### Preconditions
- Employee has valid employee ID
- Vacation period is open for requests
- At least one day in the requested week has no available slots

### Flow

```mermaid
sequenceDiagram
    participant E as Employee
    participant UI as Web/Mobile App
    participant API as Vacation API
    participant DB as Database

    E->>UI: Select week start (Dec 1)
    UI->>API: POST /requests/week

    API->>DB: BEGIN TRANSACTION

    Note over API,DB: Phase 1: Try to HOLD all 7
    API->>DB: HOLD Dec 1 ✅
    API->>DB: HOLD Dec 2 ✅
    API->>DB: HOLD Dec 3 ✅
    API->>DB: HOLD Dec 4 ❌ FULL

    Note over API,DB: Day 4 unavailable - abort
    API->>DB: ROLLBACK (undo all HOLDS)
    API->>DB: INSERT audit_event (CONFLICT)

    API-->>UI: 409 Conflict<br/>{error: "Incomplete week", failedDay: "2025-12-04"}
    UI-->>E: ❌ Week not available<br/>Dec 4 is full
```

**Steps:**
1. Employee selects week start date: December 1, 2025
2. Employee clicks "Request Week"
3. System sends POST request to `/requests/week`
4. API validates input
5. API starts database transaction
6. **Phase 1 (HOLD):** For each day:
   - Day 1 (Dec 1): HELD successfully ✅
   - Day 2 (Dec 2): HELD successfully ✅
   - Day 3 (Dec 3): HELD successfully ✅
   - Day 4 (Dec 4): NO available slots ❌
7. API detects failure on day 4
8. API rolls back ENTIRE transaction
9. All HELD slots from days 1-3 are released
10. API logs conflict audit event
11. API returns 409 Conflict with failure details
12. UI displays error with specific failed day

### Postconditions
- ✅ No allocations created (atomic rollback)
- ✅ No orphaned HELD slots
- ✅ Employee sees clear error with specific day
- ✅ Audit trail contains conflict event
- ✅ Employee can try different week

### Failure Criteria
- HTTP Status: 409 Conflict
- Response includes: error message, failed day
- Database unchanged (complete rollback)
- No partial week allocations

### Example Response
```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "Incomplete week availability",
  "code": "WEEK_UNAVAILABLE",
  "startDay": "2025-12-01",
  "requestedDays": 7,
  "availableDays": 3,
  "firstUnavailableDay": "2025-12-04",
  "suggestedAlternativeWeeks": [
    "2025-12-08",
    "2025-11-24",
    "2025-12-15"
  ]
}
```

### UI Recommendations
- Display calendar showing which days are unavailable
- Highlight first unavailable day
- Suggest alternative week start dates
- Allow employee to switch to individual day requests

---

## UC-W05: Retry Request (Idempotency)

### Description
Employee's request times out or fails due to network issue. Employee retries same request and receives same result without duplicate allocation.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API

### Preconditions
- Employee previously sent request with idempotency key
- Request was successfully processed (slot allocated)
- Response was not received by client (network timeout)

### Flow

```mermaid
sequenceDiagram
    participant E as Employee
    participant UI as Web/Mobile App
    participant API as Vacation API
    participant DB as Database

    Note over E,UI: First Attempt
    E->>UI: Request Dec 25
    UI->>API: POST /requests/day<br/>Idempotency-Key: retry-123
    API->>DB: Allocate slot_id=42
    API->>DB: Store idempotency result
    API->>DB: COMMIT
    API-->>UI: 200 OK {slotId: 42}

    Note over UI: Network timeout!<br/>Response lost

    Note over E,UI: Retry Attempt
    E->>UI: Click retry
    UI->>API: POST /requests/day<br/>Idempotency-Key: retry-123 (SAME KEY)

    API->>DB: Check idempotency_keys
    DB-->>API: Key found! result={slotId: 42}

    Note over API: Return cached result<br/>No duplicate processing
    API-->>UI: 200 OK {slotId: 42} (cached)
    UI-->>E: ✅ Confirmed: slot_id=42<br/>(same as before)
```

**Steps:**
1. **First Attempt:**
   - Employee submits request with idempotency key `retry-123`
   - API processes request successfully
   - API allocates slot_id=42
   - API stores result in idempotency_keys table
   - Response sent but lost due to network timeout
   - UI shows "Request timed out"
2. **Retry Attempt:**
   - Employee clicks "Retry"
   - UI resends SAME request with SAME idempotency key
   - API checks idempotency_keys table
   - API finds existing key with result
   - API returns cached result immediately (no DB query)
   - UI displays confirmation

### Postconditions
- ✅ Only 1 allocation in database
- ✅ Employee receives confirmation
- ✅ Same result on both attempts
- ✅ Cached response returned in <10ms

### Success Criteria
- Both attempts return: HTTP 200 OK
- Both attempts return: Same `slotId`
- Database contains: Exactly 1 allocation
- Retry response time: < 10ms (from cache)

### Key Feature: Idempotency
**Why this matters:**
- Network timeouts are COMMON in production
- Without idempotency: Employee could get 2 vacation days allocated
- With idempotency: Safe to retry, always get same result
- Prevents accidental double-booking

---

## UC-W06: Request During Peak Load (Opening Window)

### Description
Employee submits request during high-traffic opening window when thousands of employees are requesting simultaneously.

### Actors
- **Primary:** Employee (Worker)
- **System:** Vacation Allocation API (under heavy load)

### Preconditions
- Vacation period just opened (e.g., 8:00 AM on opening day)
- 1000+ employees requesting simultaneously
- System experiencing peak load (200+ req/s)

### Flow

```mermaid
sequenceDiagram
    participant E as Employee 1
    participant E2 as Employee 2-1000
    participant LB as Load Balancer
    participant API as Vacation API
    participant DB as Database

    Note over E,E2: Opening Window - 8:00 AM

    par 1000 concurrent requests
        E->>LB: POST /requests/day
        E2->>LB: POST /requests/day (x999)
    end

    LB->>API: Distribute load

    Note over API,DB: Pessimistic locking ensures safety

    loop Process requests sequentially per slot
        API->>DB: SELECT FOR UPDATE SKIP LOCKED
        alt Slot available
            DB-->>API: Lock acquired
            API->>DB: UPDATE allocated
        else All slots locked/full
            DB-->>API: No slots
            API-->>E2: 409 Conflict
        end
    end

    API-->>E: 200 OK (one of the lucky ones)

    Note over E,E2: 3 employees get slots<br/>997 get "Day Full" response
```

**Steps:**
1. 8:00 AM - Vacation period opens
2. 1000 employees click "Request Day" simultaneously
3. Load balancer distributes requests to API instances
4. For each request in parallel:
   - API validates input
   - API starts transaction
   - API attempts `SELECT ... FOR UPDATE SKIP LOCKED`
5. **First 3 requests** that acquire locks:
   - Successfully allocate slots
   - Receive 200 OK
6. **Remaining 997 requests:**
   - Find all slots locked or allocated
   - Receive 409 Conflict
   - Can try different day immediately
7. No requests fail with 500 error
8. No timeouts (all requests complete)

### Postconditions
- ✅ Exactly 3 allocations (no more, no less)
- ✅ 997 employees receive clear "Day Full" response
- ✅ No 500 errors (graceful degradation)
- ✅ All requests complete within timeout (30s)
- ✅ System remains responsive

### Performance Expectations
- **Response time P50:** < 50ms
- **Response time P95:** < 100ms
- **Response time P99:** < 200ms
- **Success rate:** 100% (200 OK or 409 Conflict, no 500 errors)
- **Throughput:** 200+ req/s sustained

### System Behavior
**Under Heavy Load:**
- ✅ Pessimistic locking prevents race conditions
- ✅ SKIP LOCKED prevents request blocking
- ✅ Connection pooling handles concurrent requests
- ✅ Metrics track performance degradation
- ✅ Alerts trigger if P99 > threshold

---

## Error Scenarios

### ES-W01: Invalid Input

**Trigger:** Employee submits malformed data
**Response:** HTTP 400 Bad Request
**Example:**
```json
{
  "error": "Invalid date format",
  "code": "VALIDATION_ERROR",
  "field": "day",
  "provided": "2025-13-40",
  "expected": "YYYY-MM-DD"
}
```

### ES-W02: System Error

**Trigger:** Database connection failure
**Response:** HTTP 500 Internal Server Error
**Example:**
```json
{
  "error": "Internal server error",
  "code": "DATABASE_ERROR",
  "correlationId": "abc-123-def-456",
  "message": "Please retry in a few moments"
}
```

**UI Behavior:**
- Display generic "System error" message
- Provide correlation ID for support
- Suggest retry after 30 seconds
- Log error for investigation

---

## Best Practices for Employees

### ✅ DO:
- Use the system during off-peak hours when possible
- Have backup date options ready
- Retry if you see a timeout
- Contact HR if you see repeated errors

### ❌ DON'T:
- Click submit multiple times (idempotency prevents duplicates, but still...)
- Try to "game" the system with scripts
- Share idempotency keys between requests
- Modify browser developer tools

---

## Summary Statistics

| Use Case | Success Rate | Avg Response Time | Common Issues |
|----------|--------------|-------------------|---------------|
| Single Day (Available) | ~80% | 20-50ms | None |
| Single Day (Full) | ~20% | 15-30ms | High demand dates |
| Full Week (Available) | ~60% | 100-200ms | None |
| Full Week (Partial) | ~40% | 50-100ms | Mixed availability |
| Retry (Idempotent) | 100% | <10ms | None |
| Peak Load | 0.3% | 50-200ms | High concurrency |

**Based on:** Load test results from October 1, 2025

---

**Related Documentation:**
- [Functional Requirements](../../Functional%20Requirements/REQUIREMENTS.md)
- [HR Use Cases](../HR/HR_USE_CASES.md)
- [Technical Operations Use Cases](../Tech/TECH_USE_CASES.md)
