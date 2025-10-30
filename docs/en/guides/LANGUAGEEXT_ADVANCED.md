# LanguageExt - Advanced Functional Programming in C#

Last Updated: 2025-10-30

## What is LanguageExt?

LanguageExt is a library that brings functional programming from F# and Haskell to C#:

- **Either<L, R>**: Railway-oriented programming for error handling
- **Option<T>**: Functional null-safety
- **TryAsync<T>**: Async operations composition with exception handling
- **Eff<RT>**: Effects system for composable operations
- **Reader<E, A>**: Functional dependency injection
- **Validation<E, A>**: Validation error accumulation
- **Seq<T>**: Immutable collections with functional LINQ operations

**Official documentation**: <https://github.com/louthy/language-ext>

## Current Usage in piloto-Net

### Basic Level (Already Implemented)

#### Either<Error, T> - Railway-Oriented Programming

```csharp
// All methods return Either<Error, T>
public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
{
    var validationResult = RequestValidation.ValidateDayRequest(request);
    if (validationResult.IsLeft)
        return validationResult.Map(_ => new AllocationResult(false, "INVALID"));

    // ... business logic

    return Right<Error, AllocationResult>(result);
}
```

**Advantages**:

- No try-catch for flow control
- Explicit errors in return type
- Composition with `Bind`, `Map`, `Match`

#### Option<T> - Null Safety

```csharp
// Instead of nullable values
Task<Option<Slot>> FindExistingAllocationAsync(...);

// Usage with pattern matching
var decision = existingAllocation.Match(
    Some: slot => AllocationDecision.AlreadyAllocated.Create(slot.SlotId),
    None: () => slotsAvailable
        ? AllocationDecision.CanAllocate.Instance
        : AllocationDecision.NoSlotsAvailable.Instance);
```

**Advantages**:

- No more `NullReferenceException`
- Forces programmer to handle None case
- LINQ composition

#### Match - Functional Pattern Matching

```csharp
return result.Match(
    Right: allocation => Ok(allocation),
    Left: error => error.Code switch
    {
        "NO_SLOTS" => StatusCode(409, error),
        "INVALID_DATE" => BadRequest(error),
        _ => StatusCode(500, error)
    });
```

## Advanced Features

### 1. TryAsync<T> - Async Composition with Exceptions

#### Problem It Solves

```csharp
// Traditional code with nested try-catch
public async Task<AllocationResult> AllocateAsync(DayRequest request)
{
    try
    {
        var validated = await ValidateAsync(request);
        try
        {
            var allocated = await AllocateSlotAsync(validated);
            try
            {
                await AuditAsync(allocated);
                return allocated;
            }
            catch (AuditException ex)
            {
                // Handle audit error
            }
        }
        catch (AllocationException ex)
        {
            // Handle allocation error
        }
    }
    catch (ValidationException ex)
    {
        // Handle validation error
    }
}
```

#### Solution with TryAsync

```csharp
public TryAsync<AllocationResult> AllocateAsync(DayRequest request) =>
    from validated in TryAsync(() => ValidateAsync(request))
    from allocated in TryAsync(() => AllocateSlotAsync(validated))
    from audited in TryAsync(() => AuditAsync(allocated))
    select allocated;

// Execute with error handling
var result = await AllocateAsync(request).Match(
    Succ: allocation => Ok(allocation),
    Fail: ex => StatusCode(500, new { error = ex.Message }));
```

**Advantages**:

- Clean async operations composition
- Automatic exception handling
- Easy to test (lazy evaluation)
- Error recovery with `Match`

#### Real Example in piloto-Net

```csharp
// ErrorHandlingVacationServiceDecorator.cs (line 22)
return await TryAsync(async () =>
    await inner.AllocateDayAsync(request, idempotencyKey, traceId, requestId))
.Match(
    Succ: result => result,
    Fail: ex =>
    {
        logger.LogError(ex, "Unhandled exception in AllocateDayAsync");
        return Left<Error, AllocationResult>(VacationError.UnexpectedError(ex));
    });
```

### 2. Eff<RT> - Effects System with Runtime

#### Problem It Solves

```csharp
// Traditional code: hidden dependencies, hard to test
public class VacationService
{
    private readonly IVacationRepository _repo;
    private readonly ILogger _logger;

    public async Task<AllocationResult> AllocateAsync(DayRequest request)
    {
        // Dependencies injected in constructor (hidden dependencies)
        // Hard to mock for tests
        // Not obvious what side effects occur
    }
}
```

#### Solution with Eff<RT>

```csharp
// Runtime defines all dependencies explicitly
public interface IVacationRuntime
{
    IVacationRepository Repository { get; }
    ILogger<VacationServiceEff> Logger { get; }
}

// Eff<RT> makes effects explicit in the type
public static Eff<IVacationRuntime, Either<Error, AllocationResult>> AllocateDayEff(
    DayRequest request,
    string? idempotencyKey = null)
{
    return from runtime in runtime<IVacationRuntime>()
           from validated in ValidateRequest(request)
           from result in ExecuteAllocation(runtime, request, idempotencyKey)
           select result;
}

// Execute with specific runtime
var effect = AllocateDayEff(request, idempotencyKey);
var result = await effect.Run(productionRuntime);
```

**Advantages**:

- Explicit dependencies in the type
- Lazy evaluation (doesn't execute until `.Run()`)
- Easy to test with mock runtime
- Effects composition with LINQ
- Total separation between definition and execution

#### When to Use Eff<RT>

✅ **Use when**:

- You need to test complex logic without mocks
- You want effects composition
- You need multiple runtime implementations
- You want explicit lazy evaluation

❌ **DON'T use when**:

- Simple code that doesn't need composition
- Team not familiar with functional programming
- Critical performance (Eff adds minimal overhead)

### 3. Reader<E, A> - Functional Dependency Injection

#### Problem It Solves

```csharp
// Service Locator anti-pattern
public class VacationService
{
    public async Task<AllocationResult> AllocateAsync(DayRequest request)
    {
        var repo = ServiceLocator.GetService<IVacationRepository>();
        var logger = ServiceLocator.GetService<ILogger>();
        // ...
    }
}
```

#### Solution with Reader

```csharp
public interface IAllocationContext
{
    IVacationService VacationService { get; }
    ILogger Logger { get; }
    string CorrelationId { get; }
}

// Reader makes the dependency explicit
public static Reader<IAllocationContext, Task<Either<Error, AllocationResult>>>
    AllocateDayWithReader(DayRequest request)
{
    return from context in ask<IAllocationContext>()
           select context.VacationService.AllocateDayAsync(
               request,
               idempotencyKey: null,
               traceId: context.CorrelationId,
               requestId: context.CorrelationId);
}

// Execute with specific context
var reader = AllocateDayWithReader(request);
var task = reader.Run(productionContext);
var result = await task;
```

**Advantages**:

- No service locator
- Operations composition that need same context
- Easy to change context implementation
- Thread-safe by immutability

### 4. Validation<E, A> - Error Accumulation

#### Problem It Solves

```csharp
// Fail-fast: only reports first error
public Either<Error, DayRequest> ValidateRequest(string periodId, string deptId, string day)
{
    if (string.IsNullOrEmpty(periodId))
        return Left(Error.New("INVALID_PERIOD", "Period is required"));

    if (string.IsNullOrEmpty(deptId))
        return Left(Error.New("INVALID_DEPT", "Department is required"));

    // User only sees first error, must correct and retry
}
```

#### Solution with Validation (Applicative)

```csharp
public Validation<Error, DayRequest> ValidateRequestApplicative(
    string periodId, string deptId, string employeeId, string day)
{
    var validatePeriod = string.IsNullOrEmpty(periodId)
        ? Fail<Error, string>(Error.New("INVALID_PERIOD", "Period is required"))
        : Success<Error, string>(periodId);

    var validateDept = string.IsNullOrEmpty(deptId)
        ? Fail<Error, string>(Error.New("INVALID_DEPT", "Department is required"))
        : Success<Error, string>(deptId);

    var validateEmployee = string.IsNullOrEmpty(employeeId)
        ? Fail<Error, string>(Error.New("INVALID_EMPLOYEE", "Employee is required"))
        : Success<Error, string>(employeeId);

    var validateDay = string.IsNullOrEmpty(day)
        ? Fail<Error, string>(Error.New("INVALID_DAY", "Day is required"))
        : Success<Error, string>(day);

    // Combine all validations - returns ALL errors
    return (validatePeriod, validateDept, validateEmployee, validateDay)
        .Apply((p, d, e, dy) => new DayRequest(p, d, e, dy));
}

// Usage
var validation = ValidateRequestApplicative(periodId, deptId, employeeId, day);
validation.Match(
    Succ: request => Ok(request),
    Fail: errors => BadRequest(new { errors = errors.ToSeq() })); // List of ALL errors
```

**Advantages**:

- User sees all errors at once
- Better UX in forms
- Independent validations execute in parallel

### 5. Seq<T> - Functional Immutable Collections

#### Problem It Solves

```csharp
// Mutable list with side effects
public List<string> ProcessResults(List<AllocationResult> results)
{
    var slotIds = new List<string>();
    foreach (var result in results)
    {
        if (result.Success && result.SlotId != null)
        {
            slotIds.Add(result.SlotId);
        }
    }
    slotIds.Sort();
    return slotIds.Distinct().ToList(); // Inplace mutation
}
```

#### Solution with Seq

```csharp
public Seq<string> ProcessResults(Seq<AllocationResult> results) =>
    results
        .Filter(r => r.Success)
        .Map(r => r.SlotId ?? "unknown")
        .Distinct()
        .OrderBy(id => id);
```

**Advantages**:

- Immutable (thread-safe)
- Clear functional composition
- Lazy evaluation (doesn't execute until iterated)
- Optimized operations

### 6. Memoization - Functional Cache

```csharp
// Without memoization: repeated calculation
public string ValidateDay(string day)
{
    Thread.Sleep(100); // Expensive operation
    return DateTime.TryParse(day, out _) ? "VALID" : "INVALID";
}

// With memoization: result cached automatically
var validator = memo<string, string>(day =>
{
    Thread.Sleep(100); // Only executes once per input
    return DateTime.TryParse(day, out _) ? "VALID" : "INVALID";
});

// Subsequent calls are instantaneous
var result1 = validator("2026-12-25"); // Takes 100ms
var result2 = validator("2026-12-25"); // Instantaneous (cached)
```

## Comparison: Imperative vs Functional

### Example: Allocation Pipeline

#### Traditional Imperative Code

```csharp
public async Task<string> AllocateAndNotify(DayRequest request)
{
    AllocationResult allocation;
    try
    {
        allocation = await AllocateSlotAsync(request);
    }
    catch (Exception ex)
    {
        return $"Allocation failed: {ex.Message}";
    }

    try
    {
        await AuditAsync(allocation);
    }
    catch (Exception ex)
    {
        return $"Audit failed: {ex.Message}";
    }

    try
    {
        await NotifyAsync(allocation);
    }
    catch (Exception ex)
    {
        return $"Notification failed: {ex.Message}";
    }

    return $"Successfully allocated slot: {allocation.SlotId}";
}
```

#### Functional Code with LanguageExt

```csharp
public async Task<Either<Error, string>> AllocateAndNotify(DayRequest request) =>
    await AllocateSlotAsync(request)
        .BindAsync(allocation => AuditAsync(allocation).MapAsync(_ => allocation))
        .BindAsync(allocation => NotifyAsync(allocation).MapAsync(_ => allocation))
        .MapAsync(allocation => $"Successfully allocated slot: {allocation.SlotId}");
```

**Functional approach advantages**:

- 15 lines → 5 lines
- No nested try-catch
- Errors handled automatically by Either
- Clear flow composition
- Railway-oriented programming: success on right, error on left

## Incremental Migration

### Step 1: Use Either Instead of Exceptions

```csharp
// Before
public async Task<AllocationResult> AllocateAsync(DayRequest request)
{
    if (invalid) throw new ValidationException("...");
    return result;
}

// After
public async Task<Either<Error, AllocationResult>> AllocateAsync(DayRequest request)
{
    if (invalid) return VacationError.InvalidDate;
    return Right<Error, AllocationResult>(result);
}
```

### Step 2: Use Option Instead of null

```csharp
// Before
public async Task<Slot?> FindSlotAsync(string id) => ...;

// After
public async Task<Option<Slot>> FindSlotAsync(string id) => ...;
```

### Step 3: Use TryAsync for Exception Operations

```csharp
// Before
try { var result = await Operation(); }
catch (Exception ex) { /* handle */ }

// After
await TryAsync(() => Operation())
    .Match(Succ: result => ..., Fail: ex => ...);
```

### Step 4: Consider Eff<RT> for Complex Logic

Only if:

- Logic needs multiple mocks to test
- You need advanced composition
- You want to separate definition from execution

## Tests with LanguageExt

### Either Test

```csharp
[Fact]
public async Task AllocateDay_InvalidRequest_ReturnsLeft()
{
    var request = new DayRequest("", "", "", "");
    var result = await service.AllocateDayAsync(request);

    Assert.True(result.IsLeft);
    result.IfLeft(error => Assert.Equal("INVALID_DATE", error.Code));
}
```

### TryAsync Test

```csharp
[Fact]
public async Task AllocateDay_ThrowsException_CapturedInFail()
{
    var mockService = new Mock<IVacationService>();
    mockService.Setup(s => s.AllocateDayAsync(...))
        .ThrowsAsync(new InvalidOperationException("DB error"));

    var decorator = new ErrorHandlingVacationServiceDecorator(mockService.Object, logger);

    var result = await TryAsync(() => decorator.AllocateDayAsync(...))
        .Match(
            Succ: _ => false,
            Fail: ex => ex.Message.Contains("DB error"));

    Assert.True(result);
}
```

### Eff<RT> Test

```csharp
[Fact]
public async Task AllocateDayEff_WithMockRuntime_ReturnsExpected()
{
    // Arrange: Mock runtime (no Moq needed)
    var mockRuntime = new TestVacationRuntime
    {
        Repository = new InMemoryVacationRepository(),
        Logger = new NullLogger<VacationServiceEff>()
    };

    var request = new DayRequest("aaa", "bbb", "ccc", "2026-12-25");

    // Act: Run effect with mock runtime
    var effect = VacationServiceEff.AllocateDayEff(request, "test-key");
    var result = await effect.Run(mockRuntime);

    // Assert
    Assert.True(result.IsSucc);
    result.IfSucc(either => Assert.True(either.IsRight));
}
```

## Resources

- **LanguageExt GitHub**: <https://github.com/louthy/language-ext>
- **Official Wiki**: <https://github.com/louthy/language-ext/wiki>
- **Railway-Oriented Programming**: <https://fsharpforfunandprofit.com/rop/>
- **Functional C# with LanguageExt**: <https://blog.ploeh.dk/2016/02/10/types-properties-software-designing-with-types/>
- **Example code in piloto-Net**:
  - `Services/FunctionalEffects/VacationServiceEff.cs`
  - `Services/FunctionalEffects/LanguageExtAdvancedExamples.cs`
  - `Services/Decorators/ErrorHandlingVacationServiceDecorator.cs`

## Changelog

- **2025-10-30**: Initial documentation of advanced features (Eff, Reader, TryAsync, Validation)
