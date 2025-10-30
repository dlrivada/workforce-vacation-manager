# CQRS Pattern - Implementation and Analysis

**Last Updated**: 2025-10-30
**Status**: Documentation of attempted implementation
**Pilot**: piloto-Net (.NET 9 + LanguageExt)

## Executive Summary

This document describes the CQRS (Command Query Responsibility Segregation) pattern and analyzes an attempted implementation in the piloto-Net project. The implementation was initiated but encountered technical challenges that resulted in a temporary rollback. This document serves as:

1. **Educational guide** on CQRS and its application in functional architectures
2. **Post-mortem analysis** of the challenges encountered
3. **Roadmap** for a future successful implementation

## Table of Contents

- [What is CQRS?](#what-is-cqrs)
- [Pattern Benefits](#pattern-benefits)
- [CQRS + Functional Programming](#cqrs--functional-programming)
- [Proposed Architecture](#proposed-architecture)
- [Attempted Implementation](#attempted-implementation)
- [Challenges Encountered](#challenges-encountered)
- [Recommended Strategy](#recommended-strategy)
- [References](#references)

---

## What is CQRS?

**CQRS (Command Query Responsibility Segregation)** is an architectural pattern that separates read operations (queries) from write operations (commands).

### Fundamental Principles

1. **Commands**
   - Represent intentions to modify system state
   - Can fail (validations, business rules)
   - Return success/error result, not data
   - Examples: `AllocateDayCommand`, `AllocateWeekCommand`

2. **Queries**
   - Represent requests for information
   - Don't modify system state (side-effect free)
   - Always return data
   - Examples: `GetDayAllocationsQuery`, `GetAuditTrailQuery`

### Difference with CQS

CQRS extends Bertrand Meyer's CQS (Command-Query Separation) principle:

- **CQS**: Methods that return values should not have side effects
- **CQRS**: Separate data models for reads and writes

In our implementation, we use CQRS at the responsibility separation level, without fully separate data models.

---

## Pattern Benefits

### 1. Separation of Responsibilities

```mermaid
graph LR
    subgraph Commands["Commands (Write Model)"]
        CV["• Validations"]
        CB["• Business rules"]
        CS["• Side effects"]
        CA["• Audit trail"]
    end

    subgraph Queries["Queries (Read Model)"]
        QN["• No validations"]
        QD["• Direct DB access"]
        QP["• Projections"]
        QF["• Fast reads"]
    end

    style Commands fill:#ffebee,stroke:#c62828,stroke-width:3px
    style Queries fill:#e3f2fd,stroke:#1976d2,stroke-width:3px
```

### 2. Independent Optimization

- **Commands**: Can use complex transactions, validations, heavy business logic
- **Queries**: Can optimize with indexes, cache, materialized views

### 3. Scalability

- Read and write can scale independently
- Queries can use read-only replicas
- Commands can have different persistence strategies

### 4. Intent Clarity

```csharp
// ❌ Before: What does this method do?
var result = await service.ProcessDay(request);

// ✅ After: Clear intent
var result = await handler.HandleAsync(new AllocateDayCommand(...));
```

### 5. Simplified Testing

- Commands and Queries are tested independently
- Handlers are small and focused
- Simpler mocks (one handler, one responsibility)

---

## CQRS + Functional Programming

Combining CQRS with functional programming (LanguageExt) enhances both paradigms:

### Functional Commands

```csharp
public record AllocateDayCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string Day,
    string? IdempotencyKey = null
) : ICommand<Either<Error, AllocationResult>>;
```

**Advantages**:

- Guaranteed immutability (record)
- Explicit return type with error handling (`Either<Error, T>`)
- Natural functional composition

### Functional Queries

```csharp
public record GetDayAllocationsQuery(
    string Day,
    string DeptIdHex
) : IQuery<List<DayAllocation>>;
```

**Advantages**:

- No side effects (pure read)
- Cacheable by design
- Composable with LINQ and LanguageExt

### Pattern Matching

```csharp
return await handler.HandleAsync(command)
    .Match(
        Right: result => Results.Ok(result),
        Left: error => Results.Problem(error.Message)
    );
```

---

## Proposed Architecture

### Directory Structure

```
src/Api/
├── CQRS/
│   ├── ICommand.cs              # Marker interface for commands
│   ├── IQuery.cs                # Marker interface for queries
│   ├── ICommandHandler.cs       # Command handler
│   ├── IQueryHandler.cs         # Query handler
│   │
│   ├── Commands/
│   │   ├── AllocateDayCommand.cs
│   │   ├── AllocateWeekCommand.cs
│   │   └── CleanupExpiredSlotsCommand.cs
│   │
│   ├── Queries/
│   │   ├── GetDayAllocationsQuery.cs
│   │   ├── GetAuditTrailQuery.cs
│   │   ├── CheckDuplicatesQuery.cs
│   │   ├── CheckConstraintsQuery.cs
│   │   └── GetSystemStatsQuery.cs
│   │
│   └── Handlers/
│       ├── AllocateDayCommandHandler.cs
│       ├── AllocateWeekCommandHandler.cs
│       ├── CleanupExpiredSlotsCommandHandler.cs
│       ├── GetDayAllocationsQueryHandler.cs
│       ├── GetAuditTrailQueryHandler.cs
│       ├── CheckDuplicatesQueryHandler.cs
│       ├── CheckConstraintsQueryHandler.cs
│       └── GetSystemStatsQueryHandler.cs
```

### Base Interfaces

```csharp
// Marker interface for commands
public interface ICommand<TResult>
{
    // Intentionally empty - only for type safety
}

// Marker interface for queries
public interface IQuery<TResult>
{
    // Intentionally empty - only for type safety
}

// Handler to execute commands
public interface ICommandHandler<in TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command);
}

// Handler to execute queries
public interface IQueryHandler<in TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query);
}
```

### Complete Example: AllocateDay

#### 1. Command

```csharp
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Models;

namespace VacationApi.CQRS.Commands;

public record AllocateDayCommand(
    string PeriodIdHex,
    string DeptIdHex,
    string EmployeeIdHex,
    string Day,
    string? IdempotencyKey = null,
    string? TraceId = null,
    string? RequestId = null
) : ICommand<Either<Error, AllocationResult>>;
```

#### 2. Handler

```csharp
using LanguageExt;
using LanguageExt.Common;
using VacationApi.Services;
using VacationApi.Models;

namespace VacationApi.CQRS.Handlers;

public class AllocateDayCommandHandler(IVacationService vacationService)
    : ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>>
{
    public async Task<Either<Error, AllocationResult>> HandleAsync(AllocateDayCommand command)
    {
        var request = new DayRequest(
            command.PeriodIdHex,
            command.DeptIdHex,
            command.EmployeeIdHex,
            command.Day);

        return await vacationService.AllocateDayAsync(
            request,
            command.IdempotencyKey,
            command.TraceId,
            command.RequestId);
    }
}
```

#### 3. Registration with Scrutor

```csharp
using Scrutor;

public static class CqrsConfiguration
{
    public static IServiceCollection AddCqrs(this IServiceCollection services)
    {
        // Auto-register all command handlers
        services.Scan(scan => scan
            .FromAssemblyOf<ICommand<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        // Auto-register all query handlers
        services.Scan(scan => scan
            .FromAssemblyOf<IQuery<object>>()
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)))
            .AsImplementedInterfaces()
            .WithScopedLifetime());

        return services;
    }
}
```

#### 4. Usage in Endpoints

```csharp
private static async Task<IResult> AllocateDay(
    [FromBody] DayRequest request,
    ICommandHandler<AllocateDayCommand, Either<Error, AllocationResult>> handler,
    ILogger logger,
    HttpContext context)
{
    var command = new AllocateDayCommand(
        request.PeriodIdHex,
        request.DeptIdHex,
        request.EmployeeIdHex,
        request.Day,
        context.Request.Headers["Idempotency-Key"].FirstOrDefault(),
        context.Request.Headers["X-Trace-ID"].FirstOrDefault(),
        context.Request.Headers["X-Request-ID"].FirstOrDefault());

    var either = await handler.HandleAsync(command);

    return either.Match(
        Right: result => result.Status switch
        {
            "SUCCESS" => Results.Ok(new DayResponse(result.Status, request.Day, result.SlotId)),
            "FULL" => Results.Conflict(new DayResponse(result.Status, request.Day)),
            _ => Results.BadRequest(new DayResponse(result.Status, request.Day))
        },
        Left: error => Results.Problem(error.Message)
    );
}
```

---

## Attempted Implementation

### Timeline

1. **Phase 1**: Creation of base interfaces (ICommand, IQuery, ICommandHandler, IQueryHandler)
2. **Phase 2**: Implementation of Commands (AllocateDay, AllocateWeek, CleanupExpired)
3. **Phase 3**: Implementation of Queries (GetDayAllocations, GetAuditTrail, etc.)
4. **Phase 4**: Implementation of Handlers
5. **Phase 5**: Scrutor configuration for auto-registration
6. **Phase 6**: Endpoints refactoring
7. **Phase 7**: Compilation → **32 errors**
8. **Phase 8**: Complete rollback

### Code Created

17 files were created:

- 4 base interfaces
- 3 commands
- 5 queries
- 8 handlers
- 1 DI configuration

**Total lines of code**: ~500 LOC

---

## Challenges Encountered

### 1. Compilation Errors (32 errors)

#### Error Type 1: Missing `using LanguageExt`

```
error CS0246: The type or namespace name 'Either<,>' could not be found
```

**Affected files**: Commands and Handlers
**Cause**: Forgot to include `using LanguageExt;` and `using LanguageExt.Common;`

#### Error Type 2: Model types not found

```
error CS0246: The type or namespace name 'DayAllocation' could not be found
```

**Affected files**: Queries and Handlers
**Cause**: Missing `using VacationApi.Models;` in Query files

#### Error Type 3: Generic constraint violations

```
error CS0311: The type 'AllocateDayCommand' cannot be used as parameter type 'TCommand'
```

**Cause**: Inconsistency between `ICommand<TResult>` definition and its use in handlers

#### Error Type 4: Optional parameters poorly ordered

```
error CS1737: Optional parameters must appear after all required parameters
```

**Location**: `AdminHREndpoints.GetAuditTrail`
**Cause**: Optional parameter `IConfiguration configuration = null!` before other parameters

### 2. Dependency Complexity

The implementation required:

- Correctly import all namespaces in 17 files
- Define result types for each Query
- Maintain coherence between Commands, Handlers and existing Service layer

### 3. Lack of Incremental Verification

**Process error**: All files were implemented before verifying compilation
**Consequence**: 32 accumulated errors difficult to resolve together

---

## Recommended Strategy

### Incremental Approach

#### Phase 0: Preparation

- [ ] Define all necessary result types (`DayAllocation`, `AuditEvent`, etc.)
- [ ] Create template with all necessary `using` statements
- [ ] Configure static analysis (Roslyn analyzers)

#### Phase 1: Core Interfaces (✅ Compilation)

- [ ] Create `ICommand<TResult>`
- [ ] Create `IQuery<TResult>`
- [ ] Create `ICommandHandler<TCommand, TResult>`
- [ ] Create `IQueryHandler<TQuery, TResult>`
- [ ] **Checkpoint**: `dotnet build` must pass

#### Phase 2: One Test Command (✅ Compilation + Tests)

- [ ] Implement `AllocateDayCommand`
- [ ] Implement `AllocateDayCommandHandler`
- [ ] Register in DI manually (without Scrutor yet)
- [ ] Refactor `/requests/day` endpoint
- [ ] **Checkpoint**: `dotnet build && dotnet test` must pass

#### Phase 3: Rest of Commands (✅ Compilation + Tests)

- [ ] Implement `AllocateWeekCommand` + Handler
- [ ] Implement `CleanupExpiredSlotsCommand` + Handler
- [ ] Refactor corresponding endpoints
- [ ] **Checkpoint**: `dotnet build && dotnet test` must pass

#### Phase 4: One Test Query (✅ Compilation + Tests)

- [ ] Implement `GetDayAllocationsQuery`
- [ ] Implement `GetDayAllocationsQueryHandler`
- [ ] Refactor `/admin/day-allocations` endpoint
- [ ] **Checkpoint**: `dotnet build && dotnet test` must pass

#### Phase 5: Rest of Queries (✅ Compilation + Tests)

- [ ] Implement remaining queries + handlers
- [ ] Refactor admin endpoints
- [ ] **Checkpoint**: `dotnet build && dotnet test` must pass

#### Phase 6: Auto-registration with Scrutor

- [ ] Create `CqrsConfiguration.AddCqrs()`
- [ ] Replace manual registrations
- [ ] Verify DI resolves correctly
- [ ] **Checkpoint**: `dotnet build && dotnet test` must pass

#### Phase 7: Documentation and ADR

- [ ] Create ADR documenting decision to adopt CQRS
- [ ] Update architecture documentation
- [ ] Usage examples for the team

### Estimated Time

- Phase 0: 1 hour (preparation)
- Phase 1: 30 minutes (interfaces)
- Phase 2: 2 hours (first complete command with tests)
- Phase 3: 1 hour (remaining commands)
- Phase 4: 1.5 hours (first query with tests)
- Phase 5: 2 hours (remaining queries)
- Phase 6: 1 hour (Scrutor)
- Phase 7: 1 hour (docs)

**Total**: ~10 hours of focused work

### Recommended Tools

1. **Roslyn Analyzers**

   ```xml
   <PackageReference Include="SonarAnalyzer.CSharp" Version="9.x" />
   ```

2. **File Templates** (.NET Templates)
   - Template for Commands
   - Template for Queries
   - Template for Handlers

3. **Verification Scripts**

   ```bash
   # verify-cqrs.sh
   dotnet build src/Api/Api.csproj && \
   dotnet test tests/Tests.csproj && \
   echo "✅ CQRS phase checkpoint passed"
   ```

---

## Lessons Learned

### ❌ What NOT to do

1. **Don't implement everything at once** without verifying compilation
2. **Don't assume** that all `using` statements are correct
3. **Don't skip** the result types design phase
4. **Don't refactor** multiple endpoints simultaneously

### ✅ What TO do

1. **Verify compilation** after each new file
2. **Use templates** to guarantee correct imports
3. **Test each handler** before moving to the next
4. **Make small commits** per phase
5. **Document decisions** with ADRs

---

## Comparison: Before vs. After CQRS

### Current Architecture (Without CQRS)

```mermaid
graph TD
    Endpoint["Endpoint<br/>• Validation<br/>• Mapping<br/>• Logging"]
    Service["Service<br/>• Business Logic<br/>• Validation<br/>• Repository"]
    Repository["Repository<br/>• DB Access<br/>• Mapping"]

    Endpoint --> Service
    Service --> Repository

    style Endpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style Service fill:#f3e5f5,stroke:#6a1b9a,stroke-width:2px
    style Repository fill:#ffebee,stroke:#c62828,stroke-width:2px
```

**Characteristics**:

- ✅ Simple and direct
- ✅ Fewer files
- ❌ Service does too much (SRP violation)
- ❌ Hard to test in isolation
- ❌ Reads and writes mixed

### Architecture with CQRS

```mermaid
graph TD
    subgraph Writes["WRITES (Commands)"]
        WEndpoint["Endpoint"]
        WHandler["Command Handler<br/>• Delegates to Service"]
        WService["Service<br/>• Pure Business Logic"]
        WRepo["Repository"]

        WEndpoint --> WHandler
        WHandler --> WService
        WService --> WRepo
    end

    subgraph Reads["READS (Queries)"]
        REndpoint["Endpoint"]
        RHandler["Query Handler<br/>• Direct DB Access"]
        RRepo["Repository"]

        REndpoint --> RHandler
        RHandler --> RRepo
    end

    style Writes fill:#ffebee,stroke:#c62828,stroke-width:3px
    style Reads fill:#e3f2fd,stroke:#1976d2,stroke-width:3px
    style WEndpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style REndpoint fill:#e8eaf6,stroke:#3f51b5,stroke-width:2px
    style WHandler fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style RHandler fill:#fff3e0,stroke:#e65100,stroke-width:2px
    style WService fill:#f3e5f5,stroke:#6a1b9a,stroke-width:2px
```

**Characteristics**:

- ✅ Clear separation of responsibilities
- ✅ Optimized queries (without going through Service)
- ✅ Commands maintain all business logic
- ✅ Easy to test each handler independently
- ✅ Independent scalability
- ❌ More files and boilerplate code
- ❌ Initial learning curve

---

## References

### Books

- **"Implementing Domain-Driven Design"** - Vaughn Vernon (CQRS Chapter)
- **"Patterns, Principles, and Practices of Domain-Driven Design"** - Scott Millett
- **"Functional Programming in C#"** - Enrico Buonanno (LanguageExt)

### Articles

- [CQRS - Martin Fowler](https://martinfowler.com/bliki/CQRS.html)
- [CQRS Journey - Microsoft](https://docs.microsoft.com/en-us/previous-versions/msp-n-p/jj554200(v=pandp.10))
- [LanguageExt Wiki](https://github.com/louthy/language-ext/wiki)

### Code Examples

- [CQRS with MediatR](https://github.com/jbogard/MediatR/wiki)
- [Clean Architecture Template](https://github.com/jasontaylordev/CleanArchitecture)

### Tools

- **Scrutor**: <https://github.com/khellang/Scrutor>
- **LanguageExt**: <https://github.com/louthy/language-ext>
- **MediatR** (alternative): <https://github.com/jbogard/MediatR>

---

## Conclusion

The CQRS pattern is an excellent addition to a functional architecture with LanguageExt. Although the first implementation encountered technical challenges, these are completely solvable following an incremental approach.

**Next steps**:

1. Review and approve this documentation
2. Decide whether to implement CQRS following the recommended strategy
3. Create ADR (Architecture Decision Record) if approved
4. Execute incremental implementation with checkpoints

**Project status**: Stable code, compiling correctly, all tests passing (35/35 ✅).
