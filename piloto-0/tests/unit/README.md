# Piloto-0 Unit/Integration Tests

## Overview

This directory contains integration tests for the **piloto-0 (Baseline)** API. These tests verify the behavior of the baseline (original) vacation booking system, including both its functionality and its **documented problems**.

## Test Framework

- **Mocha**: Test runner
- **Chai**: Assertion library
- **Supertest**: HTTP assertions (for future E2E tests)
- **MongoDB**: Real database for integration tests

## Running Tests

### Prerequisites

MongoDB must be running. Start it with:

```bash
cd piloto-0
docker-compose up -d mongo
```

### Execute Tests

```bash
# Run all tests
npm test

# Watch mode (auto-rerun on file changes)
npm run test:watch
```

### If MongoDB is Not Available

Tests will automatically skip and display:

```text
⚠ MongoDB not available, skipping all integration tests
  To run tests: cd piloto-0 && docker-compose up -d mongo && npm test
```

## Test Coverage

Total summary: 14 tests passing, 2 pending

### Test Categories

#### 1. Health and Metrics Endpoints (1 test)

- Validates health check contract

#### 2. POST /request Endpoint (6 tests)

**Day requests (type=day):**

- Single day allocation
- Duplicate allocations (no idempotency - PROBLEM)
- Audit event recording

**Week requests (type=week):**

- 7 consecutive days allocation
- Non-atomic operations (partial failures - PROBLEM)

#### 3. Admin Endpoints (4 tests)

- `GET /admin/guaranteed-weeks` - List guaranteed week windows
- `GET /admin/overbookings` - Detect overbooking
- `POST /admin/bootstrap` - Seed demo data and capacities

#### 4. Baseline System Known Problems (4 tests)

These tests document and verify the architectural problems in the baseline (original) system:

- ❌ **Problem 1**: No idempotency - duplicate requests create duplicate allocations
- ❌ **Problem 2**: No capacity check on write - overbooking occurs
- ❌ **Problem 3**: Week requests not atomic - partial failures possible
- ❌ **Problem 4**: No transactions - race conditions possible

## Test Database

- Tests use a unique database per run: `test_legacy_vacations_{timestamp}`
- Database is automatically cleaned up after tests complete
- No impact on production/development databases

## Adding New Tests

1. Create test file in `tests/unit/` with `.test.js` extension
2. Use the existing test structure as template
3. Ensure tests clean up after themselves
4. Run tests locally before committing

## Example Test Structure

```javascript
describe('Feature Name', function() {
  it('should do something specific', async function() {
    // Arrange
    const employeeId = 'test-emp-1';

    // Act
    await db.collection('employees').updateOne(
      { employeeId },
      { $push: { vacations: { day: '2026-06-15' } } },
      { upsert: true }
    );

    // Assert
    const employee = await db.collection('employees').findOne({ employeeId });
    expect(employee).to.exist;
  });
});
```

## Notes

- These are **integration tests**, not pure unit tests
- Tests interact with real MongoDB database
- Tests document the legacy system's problems for educational purposes
- The legacy system intentionally has issues to demonstrate what NOT to do
- Modern pilots (NodeJs, .NET) fix these problems

## CI/CD

To run tests in CI pipelines:

```yaml
- name: Start MongoDB
  run: docker-compose -f piloto-0/docker-compose.yml up -d mongo

- name: Run Tests
  run: |
    cd piloto-0
    npm install
    npm test
```
