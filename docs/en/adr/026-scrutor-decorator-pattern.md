# ADR-026: Scrutor for Automatic Decorator Registration

**Status:** Accepted

**Date:** 2025-01-28

**Deciders:** Tech Lead, Senior .NET Developer

**Technical Story:** Need to apply cross-cutting concerns (validation, logging, retry, rate limiting) without code duplication

---

## Context

The piloto-Net CQRS implementation requires consistent application of cross-cutting concerns across all command and query handlers:

- **Validation**: Input validation before executing business logic
- **Auditing**: Logging all state changes for compliance
- **Retry Logic**: Transient failure handling for database operations
- **Rate Limiting**: Prevent abuse of API endpoints
- **Correlation IDs**: Request tracking across distributed operations
- **Idempotency**: Prevent duplicate operations from retries
- **Metrics**: Performance monitoring and observability
- **Caching**: Query result caching for performance

Manually adding these concerns to each handler would:

- Lead to massive code duplication (11 handlers × 8 concerns = 88 repetitions)
- Make handlers harder to test (mixed concerns)
- Create maintenance burden (change one concern = change 11 files)
- Violate Single Responsibility Principle

Forces at play:

- **Business requirements**: Audit trail, idempotency, rate limiting are mandatory
- **Technical constraints**: Need zero code duplication
- **Maintainability**: Easy to add/remove/reorder cross-cutting concerns
- **Team capabilities**: Team familiar with decorator pattern
- **Testability**: Must be able to test handlers in isolation

---

## Decision

Use **Scrutor** library for automatic decorator registration via assembly scanning with the following approach:

**Decorator Pattern Implementation:**

- Each cross-cutting concern implemented as a separate decorator class
- Decorators wrap handlers transparently
- Decorators can be added, removed, or reordered via DI configuration
- Original handlers remain pure and focused on business logic

**Scrutor Configuration:**

```csharp
services.Decorate<ICommandHandler<AllocateDayCommand>>((inner, provider) =>
    new ValidationDecorator<AllocateDayCommand>(
        new RetryDecorator<AllocateDayCommand>(
            new AuditDecorator<AllocateDayCommand>(
                new IdempotencyDecorator<AllocateDayCommand>(
                    new RateLimitDecorator<AllocateDayCommand>(
                        inner, provider.GetRequiredService<IRateLimiter>()
                    ), provider.GetRequiredService<IIdempotencyService>()
                ), provider.GetRequiredService<IAuditService>()
            ), provider.GetRequiredService<IRetryPolicy>()
        ), provider.GetRequiredService<IValidator>()
    )
);
```

**11 Decorators Implemented:**

1. **ValidationDecorator** - Validates command/query input
2. **RetryDecorator** - Handles transient failures
3. **AuditDecorator** - Logs all state changes
4. **IdempotencyDecorator** - Prevents duplicate operations
5. **RateLimitDecorator** - Prevents API abuse
6. **CorrelationIdDecorator** - Tracks requests across services
7. **MetricsDecorator** - Records performance metrics
8. **CachingDecorator** - Caches query results
9. **CircuitBreakerDecorator** - Prevents cascading failures
10. **TimeoutDecorator** - Enforces operation time limits
11. **LoggingDecorator** - Structured logging

**Ordering:** Decorators are applied in specific order for correct behavior

- Validation → Idempotency → Rate Limiting → Retry → Circuit Breaker → Timeout → Audit → Metrics → Caching → Logging → Handler

---

## Consequences

### Positive Consequences

- **Zero Code Duplication**: Cross-cutting concerns defined once, applied everywhere
- **Easy to Add/Remove**: Change DI configuration, not handler code
- **Testability**: Handlers can be tested in isolation without decorators
- **Maintainability**: Change one decorator, all handlers benefit
- **Composition**: Decorators can be combined in any order
- **Type Safety**: Compiler enforces correct decorator usage
- **Clear Separation**: Business logic separate from infrastructure concerns
- **55 Decorator Tests**: Each decorator has comprehensive test coverage

### Negative Consequences

- **Scrutor Dependency**: External library dependency (mitigated by small, stable library)
- **DI Complexity**: More complex DI configuration (mitigated by clear documentation)
- **Debugging**: Stack traces slightly deeper (mitigated by clear decorator names)
- **Learning Curve**: Team needs to understand decorator pattern (mitigated by documentation)

### Neutral Consequences

- **Performance Overhead**: Minimal (each decorator is thin wrapper, ~5-10µs per decorator)
- **Memory Overhead**: Minimal (decorators are lightweight)

---

## Alternatives Considered

### Alternative 1: Aspect-Oriented Programming (PostSharp, Fody)

**Pros:**

- Cleaner syntax with attributes `[Audit]`, `[Retry]`
- Less DI configuration code
- Compile-time weaving for better performance

**Cons:**

- External tool modifies compiled assemblies (magic)
- Harder to debug (IL modification)
- Commercial license required for PostSharp
- Fody adds build complexity
- Not compatible with LanguageExt functional approach

**Why rejected:** Too much magic, harder to understand and debug

### Alternative 2: Manual Decorator Implementation

**Pros:**

- No external dependencies
- Complete control over implementation
- Explicit and clear

**Cons:**

- Massive code duplication (11 handlers × 8 concerns)
- High maintenance burden
- Easy to forget to apply a concern
- Violates DRY principle

**Why rejected:** Code duplication is unacceptable for maintainability

### Alternative 3: MediatR Pipeline Behaviors

**Pros:**

- Industry-standard pattern in .NET
- Built-in support for pipeline behaviors
- Rich ecosystem

**Cons:**

- Requires MediatR library
- Not compatible with our LanguageExt approach
- Less flexible than pure decorator pattern
- Forces specific abstractions

**Why rejected:** We want lightweight decorators compatible with LanguageExt

### Alternative 4: Middleware Pattern

**Pros:**

- Similar to ASP.NET Core middleware (familiar)
- Easy to understand for .NET developers

**Cons:**

- Less type-safe than decorators
- Harder to test in isolation
- More runtime overhead
- Less explicit dependencies

**Why rejected:** Decorators provide better type safety and testability

---

## Implementation Notes

- Created `Decorators/` directory with one file per decorator
- Each decorator implements same interface as handler (`ICommandHandler<T>` or `IQueryHandler<T>`)
- Decorators injected via constructor with inner handler and required services
- Scrutor configured in `Program.cs` with `services.Decorate<>()`
- Decorator order matters - carefully chosen for correct behavior:
  1. Validation first (fail fast if input invalid)
  2. Idempotency early (detect duplicates before expensive operations)
  3. Rate limiting (prevent abuse)
  4. Retry + Circuit Breaker (handle failures)
  5. Timeout (prevent hanging operations)
  6. Audit (log after retries settled)
  7. Metrics (measure final execution)
  8. Caching (query optimization)
  9. Logging last (complete context)

**Test Strategy:**

- 55 decorator tests verify each decorator in isolation
- Integration tests verify decorator composition
- Contract tests ensure decorators don't break handler contracts

**Timeline:**

- Day 1: Research Scrutor and decorator pattern
- Day 2-3: Implement core decorators (Validation, Audit, Retry)
- Day 4-5: Implement remaining decorators
- Day 6: Configure Scrutor and test composition
- Day 7: Write comprehensive tests

**Dependencies:**

- [ADR-013](013-adopt-cqrs-pattern.md) - CQRS pattern provides handlers to decorate
- [ADR-012](012-adopt-languageext-functional-programming.md) - LanguageExt for functional composition

---

## Related Decisions

- [ADR-013](013-adopt-cqrs-pattern.md) - CQRS handlers are decorated
- [ADR-012](012-adopt-languageext-functional-programming.md) - Functional programming complements decorators
- [ADR-004](004-complete-audit-trail.md) - Audit decorator implements audit trail

---

## References

- [Decorator Pattern Documentation](../architecture/DECORATOR_PATTERN.md)
- [Scrutor GitHub](https://github.com/khellang/Scrutor)
- [Dependency Injection with Scrutor Guide](../guides/DEPENDENCY_INJECTION_SCRUTOR.md)
- [Gang of Four - Decorator Pattern](https://en.wikipedia.org/wiki/Decorator_pattern)
- [Clean Architecture - Cross-Cutting Concerns](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
