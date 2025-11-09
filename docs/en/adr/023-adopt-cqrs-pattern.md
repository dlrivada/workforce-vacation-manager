# ADR-023: CQRS Pattern for Command/Query Separation

**Status:** Accepted

**Date:** 2025-01-22

**Deciders:** Tech Lead, Senior .NET Developer

**Technical Story:** Refactoring piloto-Net to improve maintainability and testability

---

## Context

The piloto-Net implementation needed a clear separation between operations that change state (commands) and operations that read state (queries). Initial implementation mixed these concerns, making it harder to:

- Test business logic in isolation
- Apply different validation rules for reads vs writes
- Optimize read and write operations independently
- Reason about side effects

Forces at play:

- **Business requirements**: Complex validation rules for vacation allocation requests
- **Technical constraints**: Need for explicit error handling and validation pipelines
- **Performance requirements**: Different optimization strategies for reads vs writes
- **Team capabilities**: Team familiar with functional programming concepts
- **Maintainability**: Clear separation of concerns reduces cognitive load

---

## Decision

Adopt the CQRS (Command Query Responsibility Segregation) pattern in piloto-Net with the following structure:

**Commands (Write Operations):**

- `AllocateDayCommand` - Request a single day vacation
- `AllocateWeekCommand` - Request a full week vacation
- Commands are immutable records
- Commands contain all data needed for the operation
- Commands return `Either<Error, SuccessResult>` for railway-oriented programming

**Queries (Read Operations):**

- `GetDayAllocationsQuery` - Retrieve allocations for a specific day
- `GetAuditTrailQuery` - Retrieve audit events
- `GetStatsQuery` - Retrieve system statistics
- Queries never modify state
- Queries can be optimized differently than commands

**Handlers:**

- Each command/query has a dedicated handler
- Handlers are registered in DI container
- Handlers contain pure business logic
- Handlers are decorated for cross-cutting concerns (validation, auditing, retry)

**Implementation Details:**

- Commands and queries defined in `src/Api/CQRS/` directory
- Handlers in `src/Api/CQRS/Handlers/`
- LanguageExt `Either<Error, T>` for explicit error handling
- Scrutor for automatic handler registration

---

## Consequences

### Positive Consequences

- **Better Testability**: Handlers can be tested in complete isolation with mocked dependencies
- **Clear Separation**: Developers immediately know if an operation has side effects
- **Easier Validation**: Different validation rules for commands vs queries
- **Improved Documentation**: Command/query names are self-documenting
- **Decorator Pattern**: Easy to add cross-cutting concerns (logging, validation, retry, caching)
- **Type Safety**: Compiler enforces correct usage of commands and queries

### Negative Consequences

- **More Files**: Each operation requires command/query + handler (mitigated by clear organization)
- **Learning Curve**: Team needs to understand CQRS pattern (mitigated by good documentation)
- **Indirection**: Extra layer between endpoint and business logic (benefit outweighs cost)

### Neutral Consequences

- **Boilerplate**: Some repetitive structure in handlers (mitigated by consistent patterns)
- **DI Registration**: Need to register handlers in DI container (automated with Scrutor)

---

## Alternatives Considered

### Alternative 1: Traditional Service Layer

**Pros:**

- Simpler structure with fewer files
- Familiar pattern to most developers
- Less boilerplate code

**Cons:**

- Commands and queries mixed in same service classes
- Harder to apply different validation rules
- Difficult to optimize reads vs writes independently
- Side effects not immediately obvious

**Why rejected:** Mixing commands and queries reduces clarity and makes testing harder

### Alternative 2: Event Sourcing with CQRS

**Pros:**

- Complete audit trail naturally
- Time travel debugging
- Better scalability for read-heavy workloads

**Cons:**

- Much higher complexity
- Event store infrastructure required
- Overkill for this project size
- Steeper learning curve

**Why rejected:** Too complex for a pilot project comparing tech stacks

### Alternative 3: MediatR Library

**Pros:**

- Industry-standard .NET library for CQRS
- Rich ecosystem and community
- Built-in pipeline behaviors

**Cons:**

- External dependency for a pattern we can implement simply
- Adds complexity we don't need
- Not compatible with LanguageExt functional approach

**Why rejected:** We can implement CQRS pattern manually with better integration with LanguageExt

---

## Implementation Notes

- Created `CQRS/` directory structure with `Commands/`, `Queries/`, and `Handlers/` subdirectories
- All commands are immutable C# records
- Handlers return `Either<Error, T>` for railway-oriented programming
- Handlers are registered automatically using Scrutor assembly scanning
- Decorators applied in order: Validation → Retry → Auditing → Rate Limiting
- 100% test coverage on all handlers (55 unit tests for handlers)
- Contract tests verify command/query structure

**Timeline:**

- Day 1-2: Define command/query structure and base interfaces
- Day 3-4: Implement handlers with business logic
- Day 5-6: Add decorators for cross-cutting concerns
- Day 7: Write comprehensive tests

**Dependencies:**

- [ADR-014](014-adopt-languageext-functional-programming.md) - LanguageExt for Either<Error, T>
- [ADR-016](016-scrutor-decorator-pattern.md) - Scrutor for decorator registration

---

## Related Decisions

- [ADR-014](014-adopt-languageext-functional-programming.md) - Functional programming enables railway-oriented programming
- [ADR-016](016-scrutor-decorator-pattern.md) - Decorators for cross-cutting concerns on handlers
- [ADR-017](017-fscheck-property-based-testing.md) - Property-based tests verify command/query invariants

---

## References

- [CQRS Pattern Documentation](../architecture/CQRS_PATTERN.md)
- [Martin Fowler - CQRS](https://martinfowler.com/bliki/CQRS.html)
- [Microsoft CQRS Guidance](https://docs.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [LanguageExt Railway-Oriented Programming](../guides/LANGUAGEEXT_ADVANCED.md)
