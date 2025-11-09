# HATEOAS Functional Programming Summary

## Overview

I've modified the HATEOAS implementation plan to incorporate **LanguageExt functional programming patterns** and **Railway Oriented Programming (ROP)**. The main plan has been partially updated. Here's a summary of the functional approach and what remains to be done.

## Completed Changes to Main Plan

### Executive Summary (DONE)

- Added 5th goal: "Leverage Railway Oriented Programming"
- Added "Functional Programming Additions" section listing:
  - `Either<Error, T>` for explicit error handling
  - `Option<Link>` instead of nullability
  - Monadic composition with LINQ comprehension syntax
  - Pure functions with no side effects
  - Fluent, immutable link builder pattern

### Phase 1.1: Domain Models (DONE)

- **Link** record with smart constructor pattern
  - `Link.Create()` returns `Either<Error, Link>` (validated)
  - `Link.CreateUnsafe()` for performance-critical paths
  - Private constructor forces validation
  - Validation for URI, rel, and HTTP method

- **IHypermediaResource** interface
  - Uses `Seq<Link>` instead of `List<Link>` (immutable)

- **LinkRelationship** static class
  - Type-safe constants: `Self`, `Cancel`, `ViewAllocations`, etc.
  - Prevents typos in string literals

### Phase 1.2: VacationLinkGenerator (CREATED separately, needs integration)

I've created a complete functional implementation in `HATEOAS_FUNCTIONAL_LINKGEN.tmp.md` with these features:

#### **Functional VacationLinkGenerator**

**Signatures:**

```csharp
public Seq<Link> GenerateDayAllocationLinks(
    string status,
    string day,
    Option<long> slotId,   // Changed from long?
    string deptIdHex)

public Seq<Link> GenerateWeekAllocationLinks(
    string status,
    string startDay,
    Option<Seq<DaySlotInfo>> slots,  // Changed from List?
    string deptIdHex)

// ROP version (demonstrates Either)
public Either<Error, Seq<Link>> GenerateDayAllocationsQueryLinksEither(
    string day,
    string deptIdHex,
    int count,
    int maxSlots)

// Simpler version (for when failures are unlikely)
public Seq<Link> GenerateDayAllocationsQueryLinks(...)

public Seq<Link> GenerateSystemStatsLinks(SlotStatsResponse slotStats)
```

**Key Functional Patterns:**

1. **Option<Link> instead of null checks:**

```csharp
private Option<Link> GenerateCancelLinkIfSuccess(
    HttpContext ctx,
    string status,
    Option<long> slotId) =>
        status == "SUCCESS"
            ? from id in slotId
              from url in Optional(_linkGenerator.GetUriByAction(...))
              select Link.CreateUnsafe(url, LinkRelationship.Cancel, "DELETE")
            : None;
```

2. **LINQ comprehension syntax** for monadic composition:

```csharp
from url in Optional(_linkGenerator.GetUriByAction(...))
select Link.CreateUnsafe(url, rel, method)
```

3. **Functional loop replacement** with `Map`:

```csharp
private Seq<Option<Link>> GenerateViewLinksForDays(
    HttpContext ctx,
    Seq<DaySlotInfo> slots,
    string deptIdHex) =>
        slots.Map(slot =>
            from url in Optional(_linkGenerator.GetUriByAction(...))
            select Link.CreateUnsafe(url, $"view-day-{slot.Day}", "GET")
        );
```

4. **Seq<T> operations** (immutable):

```csharp
return Seq(CreateSelfLink(ctx, "GET"))
    .Append(
        slotStats.Total == 0
            ? GenerateBootstrapLinkOption(ctx)
            : None
    )
    .Append(GenerateCheckConstraintsLinkOption(ctx))
    .Somes();  // Filter out None values
```

### Phase 1.3: Fluent Link Builder (CREATED separately, optional advanced pattern)

**LinkBuilder** record with fluent API:

```csharp
return LinkBuilder
    .WithSelf(ctx, "POST")
    .AddLinkOption(GenerateViewAllocationsLink(ctx, day, deptIdHex))
    .AddLinkIf(
        status == "SUCCESS" && slotId.IsSome,
        () => GenerateCancelLink(ctx, slotId.IfNone(0))
    )
    .AddLinkOption(GenerateAllocateDayLink(ctx))
    .Build();
```

**Features:**

- `AddLink(Link)` - Unconditional
- `AddLinkIf(bool, Func<Link>)` - Conditional with lazy evaluation
- `AddLinkOption(Option<Link>)` - From Option
- `AddLinksOptions(Seq<Option<Link>>)` - Multiple Options
- `AddLinkEither(Either<Error, Link>)` - ROP integration
- `BuildWith(Action<Seq<Link>>)` - With side effects (e.g., logging)

---

## Remaining Changes Needed

### Phase 2: DTO Refactoring

**Current DTOs use `List<Link>`:**

```csharp
public record DayResponseWithLinks(
    string Status,
    string Day,
    long? SlotId = null,
    List<Link>? Links = null) : IHypermediaResource
{
    public List<Link> Links { get; init; } = Links ?? new List<Link>();
}
```

**Should use `Seq<Link>`:**

```csharp
public record DayResponseWithLinks(
    string Status,
    string Day,
    Option<long> SlotId,  // Changed from long?
    Seq<Link> Links) : IHypermediaResource
{
    // No need for default initialization with Seq
    public static DayResponseWithLinks Create(
        string status,
        string day,
        Option<long> slotId,
        Seq<Link> links) =>
            new(status, day, slotId, links);
}
```

**Apply same pattern to:**

- `WeekResponseWithLinks`
- `DayAllocationsResponseWithLinks`
- `SystemStatsResponseWithLinks`

### Phase 2.2: Hypermedia Mappers

**Current mappers:**

```csharp
public static DayResponseWithLinks ToHypermedia(
    this DayResponse response,
    VacationLinkGenerator linkGenerator,
    string deptIdHex)
{
    var links = linkGenerator.GenerateDayAllocationLinks(...);
    return new DayResponseWithLinks(..., Links: links);
}
```

**Functional version should use functional composition:**

```csharp
public static Either<Error, DayResponseWithLinks> ToHypermediaEither(
    this DayResponse response,
    VacationLinkGenerator linkGenerator,
    string deptIdHex) =>
        from links in linkGenerator.GenerateDayAllocationLinksEither(
            response.Status,
            response.Day,
            Optional(response.SlotId),  // Wrap in Option
            deptIdHex
        )
        select new DayResponseWithLinks(
            response.Status,
            response.Day,
            Optional(response.SlotId),
            links
        );

// Simpler version without Either (when failures unlikely)
public static DayResponseWithLinks ToHypermedia(
    this DayResponse response,
    VacationLinkGenerator linkGenerator,
    string deptIdHex)
{
    var links = linkGenerator.GenerateDayAllocationLinks(
        response.Status,
        response.Day,
        Optional(response.SlotId),  // Wrap in Option
        deptIdHex
    );

    return new DayResponseWithLinks(
        response.Status,
        response.Day,
        Optional(response.SlotId),
        links
    );
}
```

### Phase 3: Endpoint Updates

**Current endpoint pattern:**

```csharp
app.MapPost("/requests/day", async (
    [FromBody] DayRequest request,
    ...
    [FromServices] VacationLinkGenerator linkGenerator) =>
{
    var response = new DayResponse(result.Status, request.Day, result.SlotId);
    var hypermediaResponse = response.ToHypermedia(linkGenerator, request.DeptIdHex);
    return Results.Ok(hypermediaResponse);
})
```

**No significant changes needed** - the endpoints already call the mapper which will handle the functional transformation internally.

### Phase 4: Testing Strategy

#### Unit Tests (Need Update)

**Current test:**

```csharp
[Theory]
[InlineData("SUCCESS", true)]
[InlineData("FULL", false)]
public void GenerateDayAllocationLinks_ConditionallyIncludesCancelLink(
    string status,
    bool shouldIncludeCancel)
{
    long? slotId = status == "SUCCESS" ? 12345 : null;
    var links = linkGenerator.GenerateDayAllocationLinks(
        status, "2026-12-25", slotId, "dept456"
    );

    if (shouldIncludeCancel)
        links.Should().Contain(l => l.Rel == "cancel");
}
```

**Functional version:**

```csharp
[Theory]
[InlineData("SUCCESS", true)]
[InlineData("FULL", false)]
public void GenerateDayAllocationLinks_ConditionallyIncludesCancelLink(
    string status,
    bool shouldIncludeCancel)
{
    // Arrange
    var linkGenerator = CreateLinkGenerator();
    var slotId = status == "SUCCESS"
        ? Some(12345L)
        : Option<long>.None;

    // Act
    var links = linkGenerator.GenerateDayAllocationLinks(
        status, "2026-12-25", slotId, "dept456"
    );

    // Assert - Seq<Link> works with FluentAssertions
    if (shouldIncludeCancel)
    {
        links.Should().Contain(l => l.Rel == LinkRelationship.Cancel);
    }
    else
    {
        links.Should().NotContain(l => l.Rel == LinkRelationship.Cancel);
    }
}
```

**Additional functional tests:**

```csharp
[Fact]
public void Link_Create_ValidInput_ReturnsRight()
{
    // Arrange
    var href = "https://localhost:5000/test";
    var rel = "self";
    var method = "GET";

    // Act
    var result = Link.Create(href, rel, method);

    // Assert
    result.IsRight.Should().BeTrue();
    result.IfRight(link =>
    {
        link.Href.Should().Be(href);
        link.Rel.Should().Be(rel);
        link.Method.Should().Be(method);
    });
}

[Fact]
public void Link_Create_InvalidUri_ReturnsLeft()
{
    // Arrange
    var href = "not-a-valid-uri";
    var rel = "self";
    var method = "GET";

    // Act
    var result = Link.Create(href, rel, method);

    // Assert
    result.IsLeft.Should().BeTrue();
    result.IfLeft(error =>
    {
        error.Message.Should().Contain("Invalid URI");
    });
}

[Fact]
public void GenerateViewAllocationsLink_UrlGenerationFails_ReturnsNone()
{
    // Arrange
    var linkGenerator = CreateMockLinkGeneratorReturningNull();

    // Act
    var result = linkGenerator.GenerateViewAllocationsLink(...);

    // Assert
    result.IsNone.Should().BeTrue();
}
```

#### Integration Tests (Minor Updates)

**Current integration test works fine**, but can optionally add:

```csharp
[Fact]
public async Task AllocateDay_Success_LinksAreImmutable()
{
    // ... Act
    var result = await response.Content.ReadFromJsonAsync<DayResponseWithLinks>();

    // Assert
    result!.Links.GetType().Name.Should().Contain("Seq");  // Verify immutability

    // Verify links can't be modified (Seq is immutable)
    var linkCount = result.Links.Count();
    // Attempting to modify would require creating a new Seq
}
```

---

## Summary of Functional Advantages

### Type Safety

- `Option<long>` instead of `long?` - no null reference exceptions
- `Either<Error, T>` - explicit error handling, no exceptions
- `Seq<T>` - immutable collections, thread-safe

### Composability

- LINQ comprehension syntax for chaining operations
- Monadic bind/map for transformation pipelines
- Fluent builder for complex link sets

### Testability

- Pure functions easier to test (no side effects)
- Deterministic behavior
- Clear inputs and outputs

### Maintainability

- Explicit error paths (Left vs Right)
- Type system enforces handling of None cases
- Immutability prevents accidental state changes

---

## Decision: Standard vs Fluent

The plan includes **two versions** of `VacationLinkGenerator`:

1. **Standard (Recommended for HATEOAS plan)**:
   - Uses `Option<Link>` for conditional links
   - Direct `Seq` operations (Append, Somes, etc.)
   - Less ceremony, more readable for simple cases
   - File: `VacationLinkGenerator.cs`

2. **Fluent (Optional advanced pattern)**:
   - Uses `LinkBuilder` with method chaining
   - More composable for complex scenarios
   - Better for when you have many conditional links
   - File: `VacationLinkGeneratorFluent.cs`

**Recommendation**: Use **Standard** version for the initial implementation. The fluent builder can be added later if complexity warrants it.

---

## Next Steps to Complete Integration

1. **Replace Section 1.2** in main plan with functional `VacationLinkGenerator`
2. **Add Section 1.3** (Fluent builder) as optional advanced pattern
3. **Update Phase 2** DTOs to use `Seq<Link>` and `Option<T>`
4. **Update Phase 2.2** mappers to use `Optional()` wrapper
5. **Update Phase 4** testing examples to use Option/Either
6. **Add new section** "Functional Programming Benefits" explaining ROP, Option, Seq
7. **Update ADR-032** to mention functional approach

---

## Files Created

1. **`HATEOAS_FUNCTIONAL_LINKGEN.tmp.md`** - Complete functional VacationLinkGenerator + LinkBuilder (ready to insert into main plan)
2. **`HATEOAS_FUNCTIONAL_SUMMARY.md`** (this file) - Overview of functional changes

---

**Status**: Foundation (Phase 1) functional implementation is complete. Phases 2-4 need updates to fully adopt functional patterns.
