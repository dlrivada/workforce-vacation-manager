# ADR-016: Comprehensive Testing Strategy

**Status:** Accepted

**Date:** 2024-11-20

**Deciders:** Tech Lead, QA Lead

**Technical Story:** Establishing consistent quality standards across three different technology stacks

---

## Context

The project implements the same vacation management system across three different technology stacks (Pilot-0, piloto-NodeJs, piloto-Net). Each pilot needs comprehensive testing to ensure:

- Business logic correctness (idempotency, capacity constraints, fairness)
- Performance under load (opening window scenario, concurrent requests)
- Regression prevention as code evolves
- Documentation of expected behavior

Forces at play:

- **Multi-stack environment**: Three different test frameworks (Mocha, Jest, xUnit)
- **Business criticality**: Vacation allocation errors affect employee satisfaction
- **Performance requirements**: Must handle opening window (hundreds of concurrent requests)
- **Team capabilities**: Different expertise levels across JavaScript, TypeScript, and C#
- **Maintainability**: Tests must be clear, deterministic, and fast

Current test counts:

- **Pilot-0**: 14 tests (Mocha + Chai) - documents legacy problems
- **piloto-NodeJs**: 32 tests (Jest) - unit + integration tests
- **piloto-Net**: 30 tests (xUnit) + property-based (FsCheck) + mutation (Stryker)

---

## Decision

Adopt a layered testing strategy with consistent principles across all pilots but idiomatic implementations per stack:

**Layer 1: Unit Tests**

- **Pilot-0**: Mocha + Chai (integration-style tests with real MongoDB)
- **piloto-NodeJs**: Jest with mocked dependencies
- **piloto-Net**: xUnit with mocked dependencies
- **Scope**: Business logic in isolation (services, handlers, validators)
- **Target**: 80%+ coverage of business logic (NOT infrastructure)

**Layer 2: Integration Tests**

- **All pilots**: Same frameworks as unit tests, but with real databases and services
- **Scope**: End-to-end request flows, database transactions, locking behavior
- **Examples**: Request day allocation, verify idempotency, check constraint violations

**Layer 3: Load/Stress Tests**

- **All pilots**: Artillery YAML configurations
- **Scenarios**:
  - `opening-window.yml` - Concurrent requests for last available slots
  - `stress-controlled.yml` - Gradual load increase
  - `sustained-load.yml` - Extended duration tests
- **Metrics**: Request rate, latency percentiles (p50, p95, p99), error rate

**Layer 4: Advanced Testing (.NET only)**

- **Property-based testing**: FsCheck (see [ADR-017](017-fscheck-property-based-testing.md))
  - Tests invariants across random input combinations
  - Example: "Allocating a day never exceeds 3 slots per department"
- **Mutation testing**: Stryker.NET (see [ADR-018](018-stryker-mutation-testing.md))
  - Verifies test quality by mutating code and checking if tests catch it

**Coverage Policy**

- **Include in coverage**: Business logic (services, handlers, validators)
- **Exclude from coverage**:
  - Infrastructure (Program.cs, Startup, middleware)
  - Models/DTOs (POCOs without logic)
  - Observability/telemetry wiring
  - Database initialization scripts

**Test Organization**

- Unit tests: `tests/unit/` or `api/test/` (NodeJs) or `tests/` (.NET)
- Integration tests: Same directories, clearly labeled
- Load tests: `tests/artillery/*.yml`
- Test data initialization: `tests/scripts/initialize-test-data.ps1`

---

## Consequences

### Positive Consequences

- **Consistent quality bar**: All pilots meet 80%+ business logic coverage
- **Regression prevention**: Changes breaking existing behavior caught immediately
- **Documentation**: Tests document expected behavior better than comments
- **Confidence**: Refactoring is safe with comprehensive test coverage
- **Performance visibility**: Load tests expose bottlenecks early
- **Cross-pilot learning**: Test strategies developed in one pilot inform others

### Negative Consequences

- **Maintenance overhead**: 3 different test frameworks to maintain
- **Execution time**: Comprehensive test suites take time (mitigated by parallel execution)
- **Learning curve**: Team must learn Jest, xUnit, and Mocha + Artillery
- **Infrastructure dependencies**: Integration tests require databases running

### Neutral Consequences

- **Test data management**: Each pilot needs reset/initialization scripts
- **CI integration**: All tests run on every commit (longer CI times)

---

## Alternatives Considered

### Alternative 1: Single Test Framework (e.g., Jest for all pilots)

**Pros:**

- Consistent test syntax across all pilots
- Single learning curve for the team
- Shared test utilities possible

**Cons:**

- Jest not optimal for .NET (xUnit is the standard)
- Forces non-idiomatic testing in some stacks
- Adds unnecessary dependencies

**Why rejected:** Idiomatic testing is more important than uniformity

### Alternative 2: Only Integration Tests (No Unit Tests)

**Pros:**

- Tests real behavior end-to-end
- Fewer mocks to maintain
- Catches integration issues

**Cons:**

- Slower test execution (database overhead)
- Harder to test edge cases (need to set up complex DB state)
- Debugging failures is harder (more moving parts)

**Why rejected:** Unit tests provide faster feedback and better isolation

### Alternative 3: 100% Code Coverage Target

**Pros:**

- No untested code paths
- Maximum confidence in changes

**Cons:**

- Diminishing returns (testing getters/setters provides little value)
- Encourages testing implementation details instead of behavior
- Slows down development significantly

**Why rejected:** 80% coverage of business logic is the sweet spot (excludes boilerplate)

---

## Implementation Notes

**Pilot-0 (Mocha + Chai):**

```bash
cd piloto-0
npm test  # Runs 14 tests (requires MongoDB running)
```

Tests document legacy problems (no idempotency, no capacity checks, non-atomic weeks).

**piloto-NodeJs (Jest):**

```bash
cd piloto-NodeJs/api
npm test                # Run all 32 tests
npm run test:watch      # Watch mode
npm run test:coverage   # Generate coverage report
```

Tests cover controllers, services, repositories with mocked TypeORM.

**piloto-Net (xUnit + FsCheck + Stryker):**

```bash
cd piloto-Net/tests
dotnet test                                    # Run all 30 tests
dotnet test --collect:"XPlat Code Coverage"   # Coverage
dotnet stryker                                 # Mutation testing
```

Tests cover CQRS handlers, services, integration flows.

**Load Tests (Artillery):**

```bash
cd piloto-{X}
docker-compose run --rm artillery run opening-window.yml
docker-compose run --rm artillery run stress-controlled.yml
```

**Coverage Badge Generation:**

- **NodeJs**: Uses Jest coverage JSON output
- **.NET**: Uses Coverlet + ReportGenerator with filter `+[VacationApi.Services.*]**`

**Timeline:**

- Day 1-2: Establish unit test structure for each pilot
- Day 3-4: Implement integration tests with real databases
- Day 5-6: Create Artillery load test scenarios
- Day 7-8: Set up coverage reporting and CI integration
- Day 9: Add property-based and mutation testing to .NET pilot

**Dependencies:**

- [ADR-017](017-fscheck-property-based-testing.md) - FsCheck for property-based testing (.NET)
- [ADR-018](018-stryker-mutation-testing.md) - Stryker for mutation testing (.NET)

---

## Related Decisions

- [ADR-012](012-jest-testing-framework.md) - Jest as testing framework for piloto-NodeJs
- [ADR-017](017-fscheck-property-based-testing.md) - Property-based testing with FsCheck
- [ADR-018](018-stryker-mutation-testing.md) - Mutation testing with Stryker.NET
- [ADR-015](015-adopt-cqrs-pattern.md) - CQRS handlers are unit tested in isolation

---

## References

- [Testing Documentation](../guides/TESTING.md)
- [Performance Testing Guide](../guides/performance-testing.md)
- [Artillery Load Testing](https://www.artillery.io/docs)
- [Jest Documentation](https://jestjs.io/)
- [xUnit Documentation](https://xunit.net/)
