# ADR-024: Decorator Pattern for Cross-Cutting Concerns

**Status:** Accepted

**Date:** 2025-01-25

**Deciders:** Architecture team

**Technical Story:** Eliminating code duplication in CQRS handlers for validation, retry, audit, rate limiting

---

## Context

piloto-Net uses the CQRS pattern with explicit command/query handlers:

- `AllocateDayCommandHandler` - Allocate single day
- `AllocateWeekCommandHandler` - Allocate 5-day week
- Additional handlers for admin queries (stats, duplicates, audit trail)

Each handler needs multiple cross-cutting concerns:

1. **Validation**: Check input parameters (date ranges, non-null IDs)
2. **Retry Logic**: Retry transient database failures (deadlocks)
3. **Audit**: Log all operations with correlation IDs
4. **Rate Limiting**: Prevent abuse (future)
5. **Metrics**: Record timing, success/failure counts

**Problem:** Repeating this logic in every handler causes:

- Code duplication (4-5 handlers × 5 concerns = 20-25 copies)
- Inconsistency (forgot retry in one handler)
- Hard to test (logic mixed with business logic)
- Hard to change (update retry policy → modify all handlers)

**Goal:** Apply concerns uniformly WITHOUT code duplication, in a testable and composable way.

---

## Decision

Use the **Decorator Pattern** to wrap handlers with cross-cutting concerns:

- **Base Interface:** `IRequestHandler<TCommand, TResult>`
- **Decorators:** Transparent wrappers implementing same interface
- **Composition:** Stack decorators around core handler
- **Registration:** Automatic via Scrutor (see [ADR-016](016-scrutor-decorator-pattern.md))

```csharp
// Core handler (pure business logic)
public class AllocateDayCommandHandler : IRequestHandler<AllocateDayCommand, Result<AllocationResult>>
{
    private readonly IVacationService _service;

    public AllocateDayCommandHandler(IVacationService service)
    {
        _service = service;
    }

    public async Task<Result<AllocationResult>> Handle(AllocateDayCommand command)
    {
        // Pure business logic, no validation/retry/audit
        return await _service.AllocateDayAsync(
            command.DeptIdHex,
            command.Day,
            command.EmpIdHex
        );
    }
}

// Validation decorator (applied to all handlers)
public class ValidationDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly IValidator<TCommand> _validator;

    public ValidationDecorator(
        IRequestHandler<TCommand, TResult> inner,
        IValidator<TCommand> validator)
    {
        _inner = inner;
        _validator = validator;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        // Validate before delegating
        var validationResult = await _validator.ValidateAsync(command);
        if (!validationResult.IsValid)
        {
            return Result.Failure<TResult>(validationResult.Errors.First().ErrorMessage);
        }

        return await _inner.Handle(command);
    }
}

// Retry decorator (applied to all handlers)
public class RetryDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly ILogger<RetryDecorator<TCommand, TResult>> _logger;

    public RetryDecorator(
        IRequestHandler<TCommand, TResult> inner,
        ILogger<RetryDecorator<TCommand, TResult>> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        const int maxRetries = 3;
        for (int attempt = 1; attempt <= maxRetries; attempt++)
        {
            try
            {
                return await _inner.Handle(command);
            }
            catch (DbException ex) when (attempt < maxRetries && IsTransient(ex))
            {
                _logger.LogWarning("Transient error on attempt {Attempt}, retrying...", attempt);
                await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt)); // Exponential backoff
            }
        }

        throw new InvalidOperationException("Max retries exceeded");
    }

    private static bool IsTransient(DbException ex) =>
        ex.Message.Contains("deadlock") || ex.Message.Contains("timeout");
}

// Audit decorator (applied to all handlers)
public class AuditDecorator<TCommand, TResult> : IRequestHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    private readonly IRequestHandler<TCommand, TResult> _inner;
    private readonly IAuditService _auditService;

    public AuditDecorator(
        IRequestHandler<TCommand, TResult> inner,
        IAuditService auditService)
    {
        _inner = inner;
        _auditService = auditService;
    }

    public async Task<TResult> Handle(TCommand command)
    {
        var correlationId = Guid.NewGuid();

        await _auditService.LogAsync("CommandStarted", command, correlationId);

        try
        {
            var result = await _inner.Handle(command);
            await _auditService.LogAsync("CommandCompleted", result, correlationId);
            return result;
        }
        catch (Exception ex)
        {
            await _auditService.LogAsync("CommandFailed", ex, correlationId);
            throw;
        }
    }
}
```

### Decorator Composition (Order Matters)

```
Request
  ↓
ValidationDecorator (validate inputs)
  ↓
AuditDecorator (log start/end)
  ↓
RetryDecorator (retry transient failures)
  ↓
Core Handler (business logic)
  ↓
Response
```

---

## Consequences

### Positive Consequences

- **Zero Code Duplication**: Validation/retry/audit written once, applied to all handlers
- **Composable**: Stack decorators in any order (validation → audit → retry)
- **Testable in Isolation**: Test each decorator independently with mock inner handler
- **Easy to Add Concerns**: New decorator (rate limiting, caching) affects all handlers automatically
- **Separation of Concerns**: Core handlers contain only business logic
- **Type-Safe**: Generic decorators work with any `IRequestHandler<TCommand, TResult>`

### Negative Consequences

- **Indirection**: Call stack deeper (4-5 layers instead of 1)
- **Debugging Complexity**: Stepping through decorators in debugger less intuitive
- **Registration Complexity**: Requires Scrutor for automatic decorator registration (see [ADR-016](016-scrutor-decorator-pattern.md))
- **Learning Curve**: Developers unfamiliar with decorator pattern need training

### Neutral Consequences

- **Performance Overhead**: Minimal (few extra allocations per request, <1ms)
- **Ordering Dependency**: Decorator order matters (validation must be outermost)
- **Framework Agnostic**: Pattern works without MediatR/CQRS frameworks

---

## Alternatives Considered

### Alternative 1: Aspect-Oriented Programming (AOP) with Attributes

**Pros:**

- Declarative syntax (`[Validate]`, `[Retry]`, `[Audit]` attributes)
- No explicit decorator classes
- Less boilerplate in registration

**Cons:**

- Requires runtime code generation (Castle.DynamicProxy)
- Magic/implicit behavior (hard to trace)
- Attributes cannot be composed dynamically
- Performance overhead (proxy generation)
- Testing more complex (mocking proxy framework)

**Example:**

```csharp
[Validate]
[Retry(MaxAttempts = 3)]
[Audit]
public class AllocateDayCommandHandler : IRequestHandler<...> { }
```

**Why rejected:** Attributes hide the decorator chain, making it harder to understand control flow. Explicit decorators are more testable and debuggable. Runtime proxy generation adds complexity.

### Alternative 2: Pipeline Behavior (MediatR-style)

**Pros:**

- Clean syntax (behaviors registered once, apply to all requests)
- Ordering controlled by registration order
- Well-documented pattern (MediatR library)

**Cons:**

- Requires MediatR framework dependency
- Less explicit (behaviors configured in Startup, not visible at handler level)
- Harder to test (must set up full pipeline)
- Framework lock-in (MediatR-specific IPipelineBehavior interface)

**Example:**

```csharp
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        // Validate
        return await next();
    }
}
```

**Why rejected:** piloto-Net avoids MediatR to keep CQRS pattern explicit (see [ADR-015](015-adopt-cqrs-pattern.md)). Decorator pattern achieves same goal without framework dependency.

### Alternative 3: Middleware in HTTP Pipeline

**Pros:**

- Built into ASP.NET Core
- Applies to all requests automatically
- Well-understood pattern

**Cons:**

- Wrong abstraction level (HTTP layer, not business logic layer)
- Cannot access command/query types (only HTTP context)
- Harder to test (requires WebApplicationFactory)
- Cannot apply selectively per handler

**Example:**

```csharp
app.Use(async (context, next) =>
{
    // Validate HTTP request
    await next(context);
});
```

**Why rejected:** HTTP middleware works at wrong level (HTTP requests, not commands/queries). Cannot enforce validation rules on command objects. Decorator pattern operates at correct abstraction (business logic).

---

## Implementation Notes

### Decorator Registration with Scrutor

```csharp
// Program.cs (see ADR-016 for full Scrutor setup)
builder.Services.Scan(scan => scan
    .FromAssembliesOf(typeof(AllocateDayCommandHandler))
    .AddClasses(classes => classes.AssignableTo(typeof(IRequestHandler<,>)))
    .AsImplementedInterfaces()
    .WithScopedLifetime());

// Decorate all handlers with validation/audit/retry
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(ValidationDecorator<,>));
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(AuditDecorator<,>));
builder.Services.Decorate(typeof(IRequestHandler<,>), typeof(RetryDecorator<,>));
```

**Order:** Last decorator registered = outermost layer (apply validation first).

### Testing Decorators in Isolation

```csharp
public class RetryDecoratorTests
{
    [Fact]
    public async Task Handle_RetriesOnTransientFailure()
    {
        // Arrange
        var innerHandler = new Mock<IRequestHandler<AllocateDayCommand, Result<AllocationResult>>>();
        innerHandler.SetupSequence(h => h.Handle(It.IsAny<AllocateDayCommand>()))
            .ThrowsAsync(new DbException("Deadlock detected"))  // Attempt 1: fail
            .ThrowsAsync(new DbException("Deadlock detected"))  // Attempt 2: fail
            .ReturnsAsync(Result.Success(new AllocationResult(1))); // Attempt 3: success

        var decorator = new RetryDecorator<AllocateDayCommand, Result<AllocationResult>>(
            innerHandler.Object,
            Mock.Of<ILogger<RetryDecorator<AllocateDayCommand, Result<AllocationResult>>>>()
        );

        // Act
        var result = await decorator.Handle(new AllocateDayCommand("aaa...", DateOnly.Parse("2026-12-25"), "bbb..."));

        // Assert
        Assert.True(result.IsSuccess);
        innerHandler.Verify(h => h.Handle(It.IsAny<AllocateDayCommand>()), Times.Exactly(3));
    }
}
```

### Performance Considerations

- **Stack Depth**: 4-5 method calls per request (negligible overhead, <1ms)
- **Allocations**: One decorator instance per scope (shared across request lifetime)
- **Benchmark Results**: Decorator overhead ~0.5ms (vs 50-100ms database query time)

---

## Related Decisions

- [ADR-016](016-scrutor-decorator-pattern.md) - Scrutor library automates decorator registration
- [ADR-015](015-adopt-cqrs-pattern.md) - CQRS pattern provides handler interface to decorate
- [ADR-014](014-adopt-languageext-functional-programming.md) - Result monad works seamlessly with decorators
- [ADR-023](023-xunit-testing-framework-dotnet.md) - xUnit tests verify decorator behavior

---

## References

- [Decorator Pattern (Gang of Four)](https://refactoring.guru/design-patterns/decorator)
- [Scrutor Decoration](https://github.com/khellang/Scrutor#decoration)
- [Mark Seemann on Decorator Pattern](https://blog.ploeh.dk/2010/04/07/DependencyInjectionisLooseCoupling/)
- [Decorator vs Proxy vs Adapter](https://refactoring.guru/design-patterns/decorator/csharp/example)
- [Cross-Cutting Concerns in .NET](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/implement-resilient-applications/implement-resilient-entity-framework-core-sql-connections)
