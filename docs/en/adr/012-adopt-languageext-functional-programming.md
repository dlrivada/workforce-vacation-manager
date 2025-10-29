# ADR-012: Adopt LanguageExt for Functional Programming in .NET Pilot

**Status:** Accepted

**Date:** 2025-10-28

**Deciders:** Technical Lead, Architecture Team

**Technical Story:** Strategic decision to modernize .NET pilot codebase with functional programming paradigms

---

## Context

The .NET pilot (piloto-Net) currently uses imperative/OOP style with Dapper for data access. While this approach works, we're observing several challenges as the codebase grows:

### Forces at Play

**Business Requirements:**

- Need for robust error handling across complex workflows
- Requirement for clear, composable business logic
- Demand for high reliability in concurrent scenarios
- Need for code that scales with team size and domain complexity

**Technical Constraints:**

- Existing C# 13 / .NET 9 stack provides excellent performance
- Team has growing interest in functional programming
- Need to maintain backward compatibility with existing APIs
- Must preserve current performance characteristics

**Team Capabilities:**

- Team familiar with C# but limited functional programming experience
- Growing appreciation for immutability and pure functions
- Desire for more expressive, composable code
- Need for better compile-time safety

**Strategic Considerations:**

- C# provides world-class compiler optimization
- Visual Studio / Rider offer exceptional IDE support
- Large, active .NET community
- Rich ecosystem of well-maintained professional libraries
- Functional style scales better for large teams and complex domains

---

## Decision

We will **adopt LanguageExt** (<https://github.com/louthy/language-ext>) as the foundational library for functional programming in the .NET pilot, and refactor the codebase to embrace functional paradigms.

### Key Implementation Details

1. **Add LanguageExt NuGet package** to piloto-Net project

2. **Refactor error handling** to use `Either<L, R>` instead of exceptions:

   ```csharp
   // Before
   public async Task<DaySlot> AllocateDay(string empId, DateOnly day)
   {
       if (notAvailable) throw new InvalidOperationException("No slots");
       // ...
   }

   // After
   public async Task<Either<Error, DaySlot>> AllocateDay(string empId, DateOnly day)
   {
       if (notAvailable) return Left(Error.New("No slots available"));
       // ...
   }
   ```

3. **Use `Option<T>` for nullable values**:

   ```csharp
   // Before
   public async Task<DaySlot?> FindSlot(string slotId)

   // After
   public async Task<Option<DaySlot>> FindSlot(string slotId)
   ```

4. **Leverage functional composition** with fluent API:

   ```csharp
   return await ValidateRequest(request)
       .BindAsync(AllocateSlot)
       .MapAsync(AuditAllocation)
       .MatchAsync(
           Right: slot => Ok(slot),
           Left: error => BadRequest(error.Message)
       );
   ```

5. **Immutable data structures** by default

6. **Pure functions** where possible, explicit side effects otherwise

---

## Consequences

### Positive Consequences

- **✅ Railway-Oriented Programming**: Errors flow naturally through pipelines without try-catch noise
- **✅ Compile-Time Safety**: `Either` and `Option` force handling of all code paths at compile time
- **✅ Composability**: Small, pure functions compose into complex workflows elegantly
- **✅ Testability**: Pure functions are trivial to test, no mocking needed for business logic
- **✅ Maintainability**: Functional style scales better with team size and domain complexity
- **✅ Reduced Bugs**: Immutability and explicit error handling prevent entire classes of bugs
- **✅ Performance**: LanguageExt is highly optimized, no runtime overhead
- **✅ C# Compiler**: Leverage world-class Roslyn optimizations
- **✅ IDE Support**: Full IntelliSense, debugging, refactoring in Visual Studio/Rider
- **✅ Community**: Large .NET ecosystem, extensive LanguageExt documentation
- **✅ Professional Libraries**: Access to mature, well-maintained NuGet packages
- **✅ Future-Proof**: Functional paradigms are increasingly mainstream in C#

### Negative Consequences

- **⚠️ Learning Curve**: Team needs to learn functional concepts (mitigated by gradual adoption)
- **⚠️ Verbosity**: Some functional patterns are more verbose than imperative code (mitigated by C# 13 features)
- **⚠️ Debugging**: Stack traces for async functional pipelines can be complex (mitigated by IDE tooling)
- **⚠️ Third-Party Integration**: Some libraries expect exceptions (mitigated by adapter pattern)

### Neutral Consequences

- **ℹ️ API Contracts**: External API contracts remain unchanged (HTTP responses same as before)
- **ℹ️ Database Layer**: Dapper queries unchanged, functional wrapper around them
- **ℹ️ Performance**: Negligible impact, LanguageExt is zero-allocation where possible
- **ℹ️ Code Size**: Slightly more code, but significantly more explicit and safer

---

## Alternatives Considered

### Alternative 1: Continue with Imperative/OOP Style

**Pros:**

- No learning curve
- Team already familiar
- Standard C# patterns

**Cons:**

- Error handling with exceptions is verbose and error-prone
- Nullability requires constant null-checks
- Harder to compose complex workflows
- More runtime errors slip through

**Why rejected:** Doesn't scale well for large teams and complex domains. Error handling becomes increasingly difficult.

### Alternative 2: Use F# for Business Logic

**Pros:**

- F# is functional-first
- Excellent for domain modeling
- Strong type system

**Cons:**

- Introduces second language to project
- Team unfamiliar with F#
- Harder to hire developers
- Splits codebase into two languages

**Why rejected:** Unnecessary complexity. C# with LanguageExt provides 90% of F# benefits without multi-language overhead.

### Alternative 3: Use CSharpFunctionalExtensions

**Pros:**

- Simpler than LanguageExt
- Smaller learning curve
- Good for basic Either/Option

**Cons:**

- Limited functionality compared to LanguageExt
- Smaller community
- Missing advanced functional constructs
- Less battle-tested

**Why rejected:** LanguageExt is more comprehensive and battle-tested in production environments.

---

## Implementation Notes

### Phased Rollout

**Phase 1: Core Services** (Current)

- Refactor `VacationService` to use `Either<Error, T>`
- Refactor repositories to use `Option<T>` for lookups
- Update controllers to handle `Either` results

**Phase 2: Infrastructure**

- Wrap database operations in functional style
- Convert audit logging to use functional composition

**Phase 3: Advanced Patterns**

- Introduce `Validation<T>` for complex validations
- Use `Try<T>` for exception-prone operations
- Explore `Reader` monad for dependency injection

### Migration Strategy

1. **Gradual adoption**: Start with new code, refactor existing code incrementally
2. **Adapter pattern**: Wrap imperative code in functional wrappers during transition
3. **Testing**: Maintain 100% test coverage during refactoring
4. **Documentation**: Update code comments and ADRs

### Dependencies

- **LanguageExt** v4.4.x (latest stable)
- No breaking changes to public API contracts
- Existing tests must pass with minimal changes

### Timeline

- **Week 1**: Add LanguageExt, refactor core services
- **Week 2**: Update tests, verify all functionality
- **Week 3**: Team training on functional patterns
- **Ongoing**: Apply patterns to new features

---

## Related Decisions

- [ADR-006](006-orm-vs-micro-orm.md) - ORM vs Micro-ORM (Dapper chosen, complements functional style)
- [ADR-002](002-implement-idempotency-pattern.md) - Idempotency (easier to implement with Either)
- [ADR-001](001-use-pessimistic-locking.md) - Pessimistic Locking (functional wrappers improve clarity)
- [ADR-011](011-3-tier-monolithic-architecture.md) - 3-Tier Architecture (functional style in service layer)

---

## References

- [LanguageExt GitHub](https://github.com/louthy/language-ext) - Official repository
- [LanguageExt Documentation](https://github.com/louthy/language-ext/wiki) - Comprehensive guides
- [Railway Oriented Programming](https://fsharpforfunandprofit.com/rop/) - Scott Wlaschin's foundational article
- [Functional C# with LanguageExt](https://github.com/louthy/language-ext/wiki/Thinking-Functionally) - Official guide
- [C# Functional Programming](https://enterprisecraftsmanship.com/posts/functional-c-immutability/) - Vladimir Khorikov
- [Domain Modeling Made Functional](https://pragprog.com/titles/swdddf/domain-modeling-made-functional/) - Scott Wlaschin (book)

---

**Last Updated:** 2025-10-28
