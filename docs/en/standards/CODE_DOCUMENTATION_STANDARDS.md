# Code Documentation Standards

This document defines the documentation standards for the vacation allocation system codebase (English version).

---

## Core Principles

### 1) Focus on WHY, not WHAT

Comments should explain WHY the code does something, not merely WHAT it does. The code itself should make the "what" clear.

❌ Bad:
```typescript
// Set status to ALLOCATED
slot.status = SlotStatus.ALLOCATED;
```

✅ Good:
```typescript
// Prevent concurrent requests from taking the same slot
slot.status = SlotStatus.ALLOCATED;
```

### 2) Clarity and brevity

Prefer short, clear comments. Avoid restating the code. Use precise terminology (transaction, lock, idempotency, consistency).

### 3) Junior-friendly

Assume the reader is a junior developer. Explain non-obvious concepts and trade-offs.

```typescript
// FOR UPDATE SKIP LOCKED prevents race conditions by:
// 1) Locking the row until the transaction completes
// 2) Skipping rows locked by other transactions
```

---

## Documentation Types

### A) Public API docs (JSDoc/TS and C# XML)

TypeScript example:
```typescript
/**
 * Allocates a single vacation day to an employee.
 * This operation is atomic and handles concurrent requests safely.
 *
 * @param request Allocation request containing period, department, employee, and day
 * @returns Result indicating success or if the day is full
 * @throws Never throws — all errors are returned as status codes
 */
export async function allocateDay(request: AllocateDayRequest): Promise<AllocateDayResult> {}
```

C# example:
```csharp
/// <summary>
/// Allocates a single vacation day to an employee.
/// This operation is atomic and handles concurrent requests safely.
/// </summary>
/// <param name="request">Allocation request containing period, department, employee, and day</param>
/// <param name="idempotencyKey">Optional key to prevent duplicate processing</param>
/// <returns>Result indicating success or if no slots are available</returns>
public async Task<AllocationResult> AllocateDayAsync(DayRequest request, string? idempotencyKey = null)
```

### B) Inline comments

Use sparingly for complex or non-obvious logic:
- Concurrency control mechanisms
- Transaction boundaries
- Business rule implementations
- Performance optimizations
- Security considerations

Avoid for:
- Obvious assignments
- Simple control flow
- Framework boilerplate

### C) Block comments

Explain algorithms, complex business logic, or architectural patterns.

```typescript
/*
 * Week allocation uses a two-phase commit pattern:
 * Phase 1: Mark all 7 days as HELD with timeout
 * Phase 2: Convert all HELD to ALLOCATED atomically
 * If Phase 1 fails partway, HELD slots expire automatically
 */
```

---

## Critical Sections to Document

- Database locking strategy (FOR UPDATE, SKIP LOCKED)
- Transaction boundaries and retry behavior
- Business rules and assumptions
- Performance trade-offs (indexes, caching)
- Error handling and idempotency decisions

---

## Examples from this Repo

Transaction management:
```typescript
// Start a transaction — all changes succeed or rollback together
const queryRunner = AppDataSource.createQueryRunner();
await queryRunner.connect();
await queryRunner.startTransaction();
```

Idempotency check:
```typescript
// Prevent duplicate processing on client retries
if (request.idemKey) {
  const existing = await idemRepository.findOne({ where: { scope: "alloc-day", key: request.idemKey } });
  if (existing?.responseJson) return existing.responseJson;
}
```

Database locking (C#):
```csharp
// FOR UPDATE SKIP LOCKED prevents race conditions among concurrent requests
var slotId = await connection.QueryFirstOrDefaultAsync<long?>(@"
  SELECT id FROM day_slots
  WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
    AND status = 'AVAILABLE'
  ORDER BY slot_no
  LIMIT 1
  FOR UPDATE SKIP LOCKED",
  new { periodId, deptId, day },
  transaction);
```

Business rule:
```typescript
// Maximum 3 employees can take vacation on the same day
const SLOTS_PER_DAY = 3;
```

---

## What NOT to Document

Avoid comments that:
- Restate obvious code behavior
- Explain framework/library boilerplate
- Duplicate variable names or types

---

## Maintenance Checklist

- [ ] Comments explain WHY, not WHAT
- [ ] Updated when code changes
- [ ] Understandable by junior developers
- [ ] Critical sections documented
- [ ] Public APIs have JSDoc/XML docs
