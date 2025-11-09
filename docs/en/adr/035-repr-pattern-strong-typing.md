# ADR-035: REPR Pattern - Strong Typing for Requests and Responses

**Status:** Accepted
**Date:** 2025-01-09
**Deciders:** Development Team
**Technical Story:** Implement strongly-typed API contracts for .NET pilot

## Context and Problem Statement

Minimal APIs in .NET allow flexible endpoint definitions, but this flexibility can lead to:

1. **Weak typing**: Using anonymous types or dictionaries for requests/responses
2. **Poor maintainability**: Unclear contracts between API and consumers
3. **Runtime errors**: Type mismatches discovered only at runtime
4. **Difficult testing**: Hard to mock and validate without explicit types
5. **Poor documentation**: No clear contract for API consumers

How should we structure our API endpoints to maximize type safety, maintainability, and clarity?

## Decision Drivers

- **Type Safety**: Catch errors at compile time, not runtime
- **Clarity**: Clear contracts for API consumers (frontend teams, API docs)
- **Maintainability**: Easy to refactor and evolve
- **Testability**: Straightforward to mock and validate
- **Documentation**: Self-documenting code via strong types
- **Compatibility**: Match Node.js API contract for cross-platform consistency

## Considered Options

### Option 1: Anonymous Types and Dictionaries

```csharp
app.MapPost("/requests/day", async (dynamic request) =>
{
    var day = request.day;
    var slotId = await AllocateDay(day);
    return new { status = "SUCCESS", slotId };
});
```

**Pros:**

- Quick to write
- Flexible

**Cons:**

- No compile-time type checking
- Runtime errors for typos or missing fields
- Poor IntelliSense support
- Difficult to test
- No automatic OpenAPI documentation

### Option 2: REPR Pattern (Request-Endpoint-Response)

```csharp
// Strongly-typed request
public record DayRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string Day);

// Strongly-typed response
public record DayResponse(
    string Status,
    string Day,
    long? SlotId = null);

// Endpoint with explicit types
app.MapPost("/requests/day", async (DayRequest request, IVacationService service) =>
{
    var result = await service.AllocateDayAsync(request);
    return Results.Ok(new DayResponse(result.Status, request.Day, result.SlotId));
});
```

**Pros:**

- Compile-time type safety
- Clear contract for consumers
- Automatic validation via Data Annotations
- Excellent IntelliSense support
- Easy to test with strongly-typed mocks
- Automatic OpenAPI/Swagger documentation
- Immutable by default (records)
- Pattern matching support

**Cons:**

- More code to write upfront
- Separate types for each endpoint

### Option 3: Shared DTOs Without Endpoint-Specific Naming

```csharp
public class AllocationRequest { ... }
public class AllocationResponse { ... }
```

**Pros:**

- Reusable across multiple endpoints

**Cons:**

- Unclear which endpoint uses which DTO
- Temptation to add fields for multiple use cases
- Harder to evolve independently
- Violates Single Responsibility Principle

## Decision Outcome

**Chosen option: Option 2 - REPR Pattern**

We adopt the **REPR (Request-Endpoint-Response) Pattern** with strongly-typed `record` types for all API endpoints.

### Implementation Guidelines

1. **One Request/Response pair per endpoint**:

   ```csharp
   public record DayRequest(...);           // Request for POST /requests/day
   public record DayResponse(...);          // Response for POST /requests/day
   public record WeekRequest(...);          // Request for POST /requests/week
   public record WeekResponse(...);         // Response for POST /requests/week
   ```

2. **Use C# records for immutability**:

   ```csharp
   public record DayRequest(
       [Required] string PeriodIdHex,
       [Required] string DeptIdHex,
       [Required] string EmployeeIdHex,
       [Required] string Day);
   ```

3. **Data Annotations for validation**:

   ```csharp
   public record DayRequest(
       [Required] string PeriodIdHex,
       [Required] [StringLength(32, MinimumLength = 32)] string DeptIdHex,
       ...);
   ```

4. **Descriptive XML documentation**:

   ```csharp
   /// <summary>
   /// EN: Request for allocating a single vacation day
   /// ES: Solicitud para asignar un único día de vacaciones
   /// </summary>
   /// <param name="Day">EN: Date in ISO format (YYYY-MM-DD)</param>
   public record DayRequest(...);
   ```

5. **Explicit naming convention**:
   - Requests: `{Operation}Request` (e.g., `DayRequest`, `WeekRequest`)
   - Responses: `{Operation}Response` (e.g., `DayResponse`, `WeekResponse`)
   - Admin queries: `{Entity}{Operation}Request/Response` (e.g., `DayAllocationsRequest`)

6. **Property names match API contract**:

   ```csharp
   // Match Node.js API exactly for cross-platform compatibility
   public record DayRequest(
       string PeriodIdHex,  // Not PeriodId - matches Node.js
       string DeptIdHex,    // Not DepartmentId
       string EmployeeIdHex,
       string Day);         // Not Date
   ```

### Positive Consequences

✅ **Compile-time safety**: Typos and type mismatches caught by compiler
✅ **Clear contracts**: Frontend teams know exactly what to send/expect
✅ **Self-documenting**: Types serve as documentation
✅ **Automatic validation**: Data Annotations validated automatically
✅ **OpenAPI generation**: Swagger docs generated automatically
✅ **Testability**: Easy to mock and assert with concrete types
✅ **Refactoring confidence**: Changes break compilation, not runtime
✅ **IntelliSense support**: IDE provides autocomplete and hints
✅ **Pattern matching**: Records support switch expressions and deconstruction

### Negative Consequences

⚠️ **More boilerplate**: Need to define types for each endpoint
⚠️ **Code duplication**: Some fields repeated across similar requests
⚠️ **Initial effort**: Takes time to define all types upfront

**Mitigation**: The benefits far outweigh the costs. Boilerplate is manageable with:

- Code snippets
- Source generators (future enhancement)
- Shared base records for common fields (if needed)

## Examples

### Worker Endpoints

```csharp
// POST /requests/day
public record DayRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string Day);

public record DayResponse(
    string Status,
    string Day,
    long? SlotId = null);

// POST /requests/week
public record WeekRequest(
    [Required] string PeriodIdHex,
    [Required] string DeptIdHex,
    [Required] string EmployeeIdHex,
    [Required] string StartDay);

public record WeekResponse(
    string Status,
    string StartDay,
    List<DaySlotInfo>? Slots = null);
```

### Admin Endpoints

```csharp
// GET /admin/day-allocations
public record DayAllocationsRequest(
    [Required] string Day,
    [Required] string DeptIdHex);

public record DayAllocationsResponse(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<DayAllocationSlotResponse> Slots);

// GET /admin/stats
public record SystemStatsResponse(
    SlotStatsResponse Slots,
    AuditStatsResponse Audit);

public record SlotStatsResponse(int Total, int Allocated, int Available, double UtilizationPercent);
public record AuditStatsResponse(int TotalEvents);
```

### Error Responses

```csharp
public record ErrorResponse(string ErrorCode, string Message);
```

## Compliance

### Related ADRs

- [ADR-019: Minimal APIs for .NET](./019-minimal-apis-dotnet.md) - REPR complements Minimal APIs
- [ADR-030: Adopt LanguageExt](./030-adopt-languageext-functional-programming.md) - Records work well with functional patterns
- [ADR-036: Functional Mappers](./036-functional-mappers.md) - Mappers transform between Request/Response types

### Related Documentation

- [API Contract Design](./009-api-contract-design.md) - Overall API structure
- [Code Documentation Standards](../standards/CODE_DOCUMENTATION_STANDARDS.md)

## References

- [REPR Pattern by Steve Smith](https://ardalis.com/repr-pattern/)
- [C# Records Documentation](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record)
- [ASP.NET Core Model Validation](https://learn.microsoft.com/en-us/aspnet/core/mvc/models/validation)
- [OpenAPI and Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/openapi)

## Notes

- All request/response types are defined in `src/Api/Models/DTOs.cs`
- Records are immutable by default, supporting functional programming patterns
- Property names intentionally match Node.js API (`PeriodIdHex` not `PeriodId`) for cross-platform compatibility
- Data Annotations trigger automatic validation in Minimal APIs
- Swagger/OpenAPI documentation generated automatically from these types
