# ADR-036: Functional Mappers for Type Conversions

**Status:** Accepted
**Date:** 2025-01-09
**Deciders:** Development Team
**Technical Story:** Implement pure functional mappers aligned with functional programming patterns

## Context and Problem Statement

Our .NET pilot uses functional programming extensively (LanguageExt, Railway-oriented programming, pure functions). We need to convert between:

1. **API DTOs** ↔ **Domain Commands** (e.g., `DayRequest` → `AllocateDayCommand`)
2. **Domain Results** ↔ **API Responses** (e.g., `AllocationResult` → `DayResponse`)
3. **Errors** ↔ **HTTP Error Responses** (e.g., `Error` → `ErrorResponse`)
4. **Query Results** ↔ **API Responses** (e.g., `DayAllocationsResult` → `DayAllocationsResponse`)

Traditional object-oriented mapping approaches (AutoMapper, manual constructors) don't align well with our functional architecture. How should we implement type conversions in a functional, composable way?

## Decision Drivers

- **Functional purity**: Mappers should be pure functions with no side effects
- **Composability**: Mappers should compose naturally with `Either`, `Option`, and LINQ
- **Explicit conversions**: No magic - all transformations should be visible
- **Type safety**: Compile-time guarantees for all conversions
- **Consistency**: Uniform pattern across all mapping scenarios
- **Testability**: Easy to unit test in isolation
- **No dependencies**: Avoid heavy mapping frameworks

## Considered Options

### Option 1: AutoMapper

```csharp
// Configuration
CreateMap<DayRequest, AllocateDayCommand>();
CreateMap<AllocationResult, DayResponse>();

// Usage
var command = _mapper.Map<AllocateDayCommand>(request);
var response = _mapper.Map<DayResponse>(result);
```

**Pros:**

- Convention-based mapping
- Reduces boilerplate

**Cons:**

- ❌ Runtime configuration (not compile-time safe)
- ❌ Magic behavior - unclear what happens
- ❌ Heavy dependency
- ❌ Not functional (mutable configuration)
- ❌ Difficult to debug
- ❌ Poor composability with `Either`, `Option`

### Option 2: Manual Constructors in Business Logic

```csharp
public async Task<DayResponse> AllocateDay(DayRequest request)
{
    var result = await _service.AllocateAsync(...);
    return new DayResponse(result.Status, request.Day, result.SlotId);
}
```

**Pros:**

- No external dependencies
- Explicit

**Cons:**

- ❌ Violates Single Responsibility Principle
- ❌ Business logic mixed with transformation logic
- ❌ Difficult to test transformations independently
- ❌ Duplication across similar endpoints

### Option 3: Functional Extension Methods (Pure Static Mappers)

```csharp
// Define pure mapping functions as extension methods
public static class VacationRequestMappers
{
    public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);

    public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
            headers.IdempotencyKey, headers.TraceId, headers.RequestId);
}

public static class VacationResponseMappers
{
    public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
        new(result.Status, request.Day, result.SlotId);
}

public static class VacationErrorMappers
{
    public static ErrorMapping ToDayErrorMapping(this Error error) =>
        error.Message switch
        {
            _ when error.Message.StartsWith("INVALID_DATE")
                => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
            _ when error.Message.StartsWith("INVALID_ID")
                => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
            _
                => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", error.Message))
        };
}

// Usage in endpoint
var result = await command
    .ToAllocateDayCommand(headers)
    .Pipe(service.AllocateDayAsync)
    .Map(r => r.ToDayResponse(request));
```

**Pros:**

- ✅ Pure functions (no side effects)
- ✅ Explicit conversions
- ✅ Compile-time safe
- ✅ No external dependencies
- ✅ Composes naturally with LanguageExt (`Map`, `Bind`, `Match`)
- ✅ Easy to test
- ✅ Follows functional principles
- ✅ Extension method syntax enables fluent chaining

**Cons:**

- ⚠️ More code than AutoMapper
- ⚠️ Need to define each mapper manually

## Decision Outcome

**Chosen option: Option 3 - Functional Extension Methods (Pure Static Mappers)**

We implement all type conversions as **pure, static extension methods** organized in dedicated mapper classes.

### Implementation Guidelines

1. **Static classes with extension methods**:

   ```csharp
   public static class VacationRequestMappers { ... }
   public static class VacationResponseMappers { ... }
   public static class VacationErrorMappers { ... }
   public static class AdminQueryMappers { ... }
   ```

2. **Pure functions only** (no side effects, no state):

   ```csharp
   // Good: Pure function
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
       new(result.Status, request.Day, result.SlotId);

   // Bad: Side effects
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request)
   {
       _logger.LogInformation("Mapping..."); // ❌ Side effect
       return new(result.Status, request.Day, result.SlotId);
   }
   ```

3. **Expression-bodied members** for clarity:

   ```csharp
   public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
       new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);
   ```

4. **Descriptive names with `To` prefix**:

   ```csharp
   ToDayRequest()
   ToDayResponse()
   ToAllocateDayCommand()
   ToDayErrorMapping()
   ```

5. **Accept additional context via parameters**:

   ```csharp
   // Accept original request to echo back fields
   public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
       new(result.Status, request.Day, result.SlotId);

   // Accept headers for enrichment
   public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
       new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
           headers.IdempotencyKey, headers.TraceId, headers.RequestId);
   ```

6. **Pattern matching for error mapping**:

   ```csharp
   public static ErrorMapping ToDayErrorMapping(this Error error)
   {
       var message = error.Message ?? "Unexpected error";
       return message switch
       {
           _ when startsWith("INVALID_DATE")
               => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
           _ when startsWith("INVALID_ID")
               => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
           _ when startsWith("RATE_LIMIT_EXCEEDED")
               => new ErrorMapping(429, new ErrorResponse("RATE_LIMIT_EXCEEDED", "Too many requests. Try again later.")),
           _
               => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", message))
       };

       bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
   }
   ```

7. **Compose with LanguageExt operators**:

   ```csharp
   // Map over Either
   var response = await result.Map(r => r.ToDayResponse(request));

   // Match on Either<Error, AllocationResult>
   return result.Match(
       Right: r => Results.Ok(r.ToDayResponse(request)),
       Left: e => e.ToDayErrorMapping().ToHttpResult()
   );

   // Pipe through transformation
   var command = request.ToAllocateDayCommand(headers);
   ```

### Positive Consequences

✅ **Functional purity**: All mappers are pure functions
✅ **Type safety**: Compile-time guarantees
✅ **Composability**: Works seamlessly with `Either`, `Option`, `Map`, `Bind`
✅ **Testability**: Easy to unit test transformations in isolation
✅ **No magic**: All transformations are explicit and visible
✅ **No dependencies**: Zero external mapping frameworks
✅ **Single Responsibility**: Mappers only map, business logic stays separate
✅ **Consistency**: Uniform pattern across entire codebase
✅ **Fluent syntax**: Extension methods enable readable chaining
✅ **Performance**: No reflection, no runtime configuration

### Negative Consequences

⚠️ **More code**: Need to write each mapper manually
⚠️ **Duplication**: Similar mappings for similar types

**Mitigation**:

- The explicitness is a feature, not a bug - makes transformations obvious
- Code snippets and templates reduce manual effort
- Duplication is minimal and acceptable for the benefits gained

## Examples

### Request Mappers

```csharp
public static class VacationRequestMappers
{
    // DTO → Command
    public static AllocateDayCommand ToAllocateDayCommand(this DayRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.Day,
            headers.IdempotencyKey, headers.TraceId, headers.RequestId);

    public static AllocateWeekCommand ToAllocateWeekCommand(this WeekRequest request, AllocationHeaders headers) =>
        new(request.PeriodIdHex, request.DeptIdHex, request.EmployeeIdHex, request.StartDay,
            headers.TraceId, headers.RequestId);

    // Command → DTO (for idempotency cache)
    public static DayRequest ToDayRequest(this AllocateDayCommand command) =>
        new(command.PeriodIdHex, command.DeptIdHex, command.EmployeeIdHex, command.Day);

    // HttpContext → Headers
    public static AllocationHeaders ToAllocationHeaders(this HttpContext context)
    {
        Option<string> Header(string name) =>
            context.Request.Headers.TryGetValue(name, out var values)
                ? Optional(values.FirstOrDefault()).Filter(notEmpty)
                : Option<string>.None;

        var idempotencyKey = Header("Idempotency-Key").Match(Some: v => v, None: () => null);
        var traceId = Header("X-Trace-ID").IfNone(() => Guid.NewGuid().ToString("N"));
        var requestId = Header("X-Request-ID").IfNone(() => Guid.NewGuid().ToString("N"));

        return new AllocationHeaders(idempotencyKey, traceId, requestId);

        static bool notEmpty(string value) => !string.IsNullOrWhiteSpace(value);
    }
}
```

### Response Mappers

```csharp
public static class VacationResponseMappers
{
    // AllocationResult → DayResponse
    public static DayResponse ToDayResponse(this AllocationResult result, DayRequest request) =>
        new(result.Status, request.Day, result.SlotId);

    // WeekAllocationResult → WeekResponse
    public static WeekResponse ToWeekResponse(this WeekAllocationResult result, WeekRequest request) =>
        new(result.Status, request.StartDay,
            result.Slots?.Select(s => new DaySlotInfo(s.Day, s.SlotId)).ToList());

    // int → CleanupResponse
    public static CleanupResponse ToCleanupResponse(this int deletedCount) =>
        new(deletedCount);
}
```

### Error Mappers

```csharp
public readonly record struct ErrorMapping(int StatusCode, ErrorResponse Payload);

public static class VacationErrorMappers
{
    public static ErrorMapping ToDayErrorMapping(this Error error)
    {
        var message = error.Message ?? "Unexpected error";
        return message switch
        {
            _ when startsWith("INVALID_DATE")
                => new ErrorMapping(400, new ErrorResponse("INVALID_DATE", "The provided date is invalid.")),
            _ when startsWith("INVALID_ID")
                => new ErrorMapping(400, new ErrorResponse("INVALID_ID", "One or more identifiers are invalid.")),
            _ when startsWith("RATE_LIMIT_EXCEEDED")
                => new ErrorMapping(429, new ErrorResponse("RATE_LIMIT_EXCEEDED", "Too many requests. Try again later.")),
            _ when startsWith("SERVICE_UNAVAILABLE")
                => new ErrorMapping(503, new ErrorResponse("SERVICE_UNAVAILABLE", "Allocation service is temporarily unavailable.")),
            _
                => new ErrorMapping(500, new ErrorResponse("DAY_ALLOCATION_FAILED", message))
        };

        bool startsWith(string prefix) => message.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}
```

### Admin Query Mappers

```csharp
public static class AdminQueryMappers
{
    public static DayAllocationsResponse ToResponse(this DayAllocationsResult result) =>
        new(result.Day, result.DeptIdHex, result.Count, result.MaxSlots,
            result.Slots.Select(s => new DayAllocationSlotResponse(s.SlotNo, s.EmployeeId, s.Status)).ToList());

    public static SystemStatsResponse ToResponse(this SystemStatsResult result) =>
        new(new SlotStatsResponse(result.Slots.Total, result.Slots.Allocated, result.Slots.Available, result.Slots.UtilizationPercent),
            new AuditStatsResponse(result.Audit.TotalEvents));
}
```

### Usage in Endpoints

```csharp
// POST /requests/day
app.MapPost("/requests/day", async (DayRequest request, HttpContext context, IVacationService service) =>
{
    var headers = context.ToAllocationHeaders();
    var command = request.ToAllocateDayCommand(headers);
    var result = await service.AllocateDayAsync(command);

    return result.Match(
        Right: r => Results.Ok(r.ToDayResponse(request)),
        Left: e => e.ToDayErrorMapping().ToHttpResult()
    );
});

// GET /admin/stats
app.MapGet("/admin/stats", async (IAdminService service) =>
{
    var result = await service.GetSystemStatsAsync();
    return Results.Ok(result.ToResponse());
});
```

## Comparison with Alternatives

| Aspect | AutoMapper | Manual Constructors | Functional Mappers ✅ |
|--------|------------|---------------------|----------------------|
| **Purity** | ❌ Mutable config | ✅ Can be pure | ✅ Always pure |
| **Type Safety** | ❌ Runtime | ✅ Compile-time | ✅ Compile-time |
| **Composability** | ❌ Poor with Either/Option | ⚠️ Manual | ✅ Natural |
| **Testability** | ⚠️ Integration test needed | ✅ Easy | ✅ Easy |
| **Dependencies** | ❌ Heavy | ✅ None | ✅ None |
| **Explicitness** | ❌ Magic | ✅ Explicit | ✅ Explicit |
| **SRP** | ✅ Separate | ❌ Mixed with logic | ✅ Separate |
| **Performance** | ⚠️ Reflection | ✅ Direct | ✅ Direct |

## Compliance

### Related ADRs

- [ADR-030: Adopt LanguageExt](./030-adopt-languageext-functional-programming.md) - Mappers compose with LanguageExt types
- [ADR-035: REPR Pattern](./035-repr-pattern-strong-typing.md) - Mappers transform between Request/Response types
- [ADR-023: Adopt CQRS](./023-adopt-cqrs-pattern.md) - Mappers convert DTOs to Commands/Queries

### Related Documentation

- [Pure Functional Architecture](../architecture/PURE_FUNCTIONAL_ARCHITECTURE.md)
- [Code Documentation Standards](../standards/CODE_DOCUMENTATION_STANDARDS.md)

## References

- [LanguageExt Documentation](https://github.com/louthy/language-ext)
- [Functional Programming in C#](https://www.manning.com/books/functional-programming-in-c-sharp-second-edition)
- [Railway-Oriented Programming](https://fsharpforfunandprofit.com/rop/)
- [Extension Methods in C#](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/classes-and-structs/extension-methods)

## Notes

- All mappers are defined in `src/Api/Mappers/` directory
- Mappers are pure functions - no database access, no logging, no side effects
- Extension methods enable fluent, readable transformation chains
- Pattern matching in error mappers provides flexible error code mapping
- `ErrorMapping` is a lightweight record struct to avoid allocations
- Mappers can accept additional context via parameters (headers, original request, etc.)
- Works seamlessly with LanguageExt's `Either`, `Option`, `Map`, `Bind`, `Match`
