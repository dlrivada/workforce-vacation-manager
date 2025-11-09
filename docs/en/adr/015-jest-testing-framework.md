# ADR-015: Jest Testing Framework for piloto-NodeJs

**Status:** Accepted

**Date:** 2024-12-01

**Deciders:** Tech Lead, Node.js Team, QA Lead

**Technical Story:** Need robust testing framework with TypeScript support, mocking, and coverage reporting

---

## Context

The piloto-NodeJs needed a comprehensive testing framework to ensure code quality and correctness:

**Testing Requirements:**

- **Unit Tests**: Test business logic in isolation
- **Integration Tests**: Test API endpoints with real database
- **TypeScript Support**: Seamless integration with our TypeScript codebase
- **Mocking**: Ability to mock dependencies (database, external services)
- **Coverage**: Generate code coverage reports
- **Watch Mode**: Re-run tests on file changes during development
- **Fast Execution**: Quick feedback loop for developers
- **Assertions**: Rich assertion library
- **Async Support**: Handle promises and async/await

Forces at play:

- **Business requirements**: High code quality, prevent regressions
- **Team capabilities**: Team familiar with JavaScript testing, learning new framework
- **Comparison goal**: Piloto-Net uses xUnit, need comparable testing capabilities
- **CI/CD Integration**: Must integrate with GitHub Actions
- **Developer Experience**: Fast, reliable, easy to use

---

## Decision

Adopt **Jest** as the primary testing framework for piloto-NodeJs:

**Jest Configuration:**

```javascript
// jest.config.js
module.exports = {
  preset: 'ts-jest',
  testEnvironment: 'node',
  roots: ['<rootDir>/src', '<rootDir>/test'],
  testMatch: ['**/__tests__/**/*.ts', '**/?(*.)+(spec|test).ts'],
  collectCoverageFrom: [
    'src/**/*.ts',
    '!src/**/*.d.ts',
    '!src/index.ts',
    '!src/models/**',  // Exclude POCOs
  ],
  coverageThreshold: {
    global: {
      branches: 40,
      functions: 45,
      lines: 48,
      statements: 48
    }
  },
  coverageReporters: ['text', 'lcov', 'json-summary'],
  setupFilesAfterEnv: ['<rootDir>/test/setup.ts']
};
```

**Testing Approach:**

1. **Unit Tests** (15 tests): Test services and business logic with mocked dependencies
2. **Integration Tests** (17 tests): Test controllers and endpoints with real database
3. **Test Structure**:

   ```
   test/
   ├── unit/
   │   ├── services/
   │   │   ├── allocationService.test.ts
   │   │   ├── auditService.test.ts
   │   │   └── adminService.test.ts
   │   └── repositories/
   │       └── daySlotRepository.test.ts
   ├── integration/
   │   ├── controllers/
   │   │   ├── dayController.test.ts
   │   │   ├── weekController.test.ts
   │   │   └── adminController.test.ts
   │   └── health.test.ts
   └── setup.ts
   ```

**Key Features Used:**

- **Mocking**: `jest.mock()` for dependencies
- **Spies**: `jest.spyOn()` for behavior verification
- **Async Testing**: `async/await` with Jest
- **Coverage**: `jest --coverage`
- **Watch Mode**: `jest --watch`
- **TypeScript**: `ts-jest` preset

**Example Test:**

```typescript
describe('AllocationService', () => {
  let service: AllocationService;
  let mockRepo: jest.Mocked<DaySlotRepository>;

  beforeEach(() => {
    mockRepo = {
      findAvailableSlots: jest.fn(),
      allocateSlot: jest.fn(),
      // ...
    } as any;
    service = new AllocationService(mockRepo);
  });

  it('should allocate day when slots available', async () => {
    mockRepo.findAvailableSlots.mockResolvedValue([{ id: 1, /* ... */ }]);
    mockRepo.allocateSlot.mockResolvedValue({ success: true });

    const result = await service.allocateDay(request);

    expect(result.success).toBe(true);
    expect(mockRepo.allocateSlot).toHaveBeenCalledWith(
      expect.objectContaining({ emp_id: request.emp_id })
    );
  });

  it('should reject when no slots available', async () => {
    mockRepo.findAvailableSlots.mockResolvedValue([]);

    const result = await service.allocateDay(request);

    expect(result.success).toBe(false);
    expect(result.error).toBe('No slots available');
  });
});
```

---

## Consequences

### Positive Consequences

- **Excellent TypeScript Support**: `ts-jest` provides seamless TypeScript integration
- **Fast Test Execution**: 32 tests run in ~3 seconds
- **Great Developer Experience**: Watch mode, clear error messages, helpful diffs
- **Built-in Coverage**: No additional tools needed for coverage reports
- **Rich Mocking**: Easy to mock dependencies and verify interactions
- **Parallel Execution**: Tests run in parallel by default (faster CI/CD)
- **Snapshot Testing**: Built-in snapshot testing for API responses (not used yet, but available)
- **Active Community**: Large ecosystem, many plugins, good documentation
- **CI/CD Integration**: Works perfectly with GitHub Actions

**Current Test Results:**

- **32 passing tests** (15 unit, 17 integration)
- **~48% code coverage** (lines)
- **Zero flaky tests** (deterministic)
- **~3 second execution time**

### Negative Consequences

- **Configuration Complexity**: Initial setup requires understanding Jest config (mitigated by good defaults)
- **Learning Curve**: Team needs to learn Jest syntax (mitigated by good documentation)
- **Mock Reset**: Need to remember to reset mocks between tests (mitigated by `beforeEach`)

### Neutral Consequences

- **Opinionated**: Jest has strong opinions on structure (generally a good thing)
- **Globals**: Uses global functions (`describe`, `it`, `expect`) - some teams prefer imports

---

## Alternatives Considered

### Alternative 1: Mocha + Chai + Sinon

**Pros:**

- More modular (separate assertion and mocking libraries)
- More flexible configuration
- Longer history, very stable
- Smaller core library

**Cons:**

- Requires 3+ libraries (Mocha, Chai, Sinon, Istanbul for coverage)
- More configuration required
- No built-in TypeScript support (need ts-node setup)
- Slower test execution
- More verbose syntax

**Why rejected:** Jest is more batteries-included, faster, and has better TypeScript support

### Alternative 2: Vitest

**Pros:**

- Extremely fast (Vite-based)
- Jest-compatible API
- Modern architecture
- Better ESM support

**Cons:**

- Relatively new (less mature)
- Smaller community
- Designed for Vite projects (we use Express/Node)
- Less documentation for Node.js APIs

**Why rejected:** Too new, Jest is more stable and mature for Node.js backend

### Alternative 3: AVA

**Pros:**

- Concurrent test execution
- Minimal and fast
- TypeScript support

**Cons:**

- Different syntax from Jest
- Smaller community
- Less mocking support
- No built-in coverage
- Harder to debug

**Why rejected:** Jest has better ecosystem and developer experience

### Alternative 4: Tap/Tape

**Pros:**

- Minimal dependencies
- TAP output (standard format)
- Simple API

**Cons:**

- No built-in mocking
- No coverage reporting
- No TypeScript support
- Minimal assertion library
- Very basic features

**Why rejected:** Too minimal, would need many additional libraries

---

## Implementation Notes

- Installed Jest: `npm install --save-dev jest ts-jest @types/jest`
- Created `jest.config.js` with TypeScript preset
- Created `test/setup.ts` for global test configuration
- Structured tests in `test/unit/` and `test/integration/` directories
- Configured package.json scripts:

  ```json
  {
    "scripts": {
      "test": "jest",
      "test:watch": "jest --watch",
      "test:coverage": "jest --coverage",
      "test:ci": "jest --ci --coverage --maxWorkers=2"
    }
  }
  ```

- Configured CI/CD to run tests and upload coverage reports
- Added coverage badge to README

**Test Coverage Targets:**

- **Lines**: 48% (focused on business logic)
- **Branches**: 40%
- **Functions**: 45%
- **Statements**: 48%

**Exclusions** (not counted in coverage):

- `src/index.ts` (application entry point)
- `src/models/**` (POCOs, no logic)
- Type definition files (`*.d.ts`)

**Timeline:**

- Day 1: Research Jest and configure
- Day 2: Write first unit tests (services)
- Day 3: Write integration tests (controllers)
- Day 4: Add mocking for database
- Day 5: Configure coverage thresholds
- Day 6: Integrate with CI/CD
- Day 7: Document testing conventions

**Dependencies:**

- TypeScript (ADR-017)
- ts-jest for TypeScript support
- Node.js 20+

---

## Related Decisions

- [ADR-011](011-typescript-nodejs-pilot.md) - TypeScript enables type-safe tests
- [ADR-019](019-typeorm-nodejs-pilot.md) - TypeORM repositories are easy to mock
- [ADR-009](009-database-selection.md) - Integration tests use MySQL

---

## References

- [Jest Documentation](https://jestjs.io/docs/getting-started)
- [Testing Guide](../guides/TESTING.md)
- [ts-jest Documentation](https://kulshekhar.github.io/ts-jest/)
- [Jest GitHub](https://github.com/facebook/jest)
