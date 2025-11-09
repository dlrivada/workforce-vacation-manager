# HATEOAS Implementation Plan for piloto-Net

**Status:** Draft
**Created:** 2025-11-07
**Last Updated:** 2025-11-07
**Target:** piloto-Net (ASP.NET Core + C# 13)
**Approach:** Pragmatic, state-driven HATEOAS with **Functional Programming** (LanguageExt + Railway Oriented Programming)
**Inspiration:** [90% of APIs are not RESTful](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters)

---

## Executive Summary

Implement **HATEOAS (Hypermedia as the Engine of Application State)** in the piloto-Net vacation allocation API using **functional programming patterns** (LanguageExt + Railway Oriented Programming) to:

1. **Decouple clients from URL structure** - Let the server drive navigation
2. **Encode business rules server-side** - State transitions (e.g., "can cancel", "can modify") reflected in available links
3. **Enable graceful API evolution** - Routes can change without breaking clients
4. **Demonstrate RESTful Level 3 maturity** - Complete Richardson Maturity Model implementation
5. **Leverage Railway Oriented Programming** - Composable, type-safe link generation with `Either<Error, Link>` and `Option<Link>`

**Scope:** Vacation allocation endpoints (day/week requests) + admin/HR queries

**Out of scope:** Health/metrics endpoints (no state transitions)

**Functional Programming Additions:**

- All link generation uses `Either<Error, T>` for explicit error handling
- Conditional links use `Option<Link>` instead of nullability
- Monadic composition with `Bind`, `Map`, and LINQ comprehension syntax
- Pure functions with no side effects
- Fluent, immutable link builder pattern

---

## Background & Context

### Why HATEOAS for Vacation Allocation?

The vacation allocation system has **state-driven workflows**:

- **Day slots** can be: `AVAILABLE` → `HELD` → `ALLOCATED` or back to `AVAILABLE`
- **Week allocations** follow two-phase commit: reserve 7 slots atomically, then commit or rollback
- **Admin operations** depend on current system state (e.g., can only bootstrap if empty)

These workflows are **perfect candidates for HATEOAS** because:

1. **Complex state machines**: Clients don't need to hardcode "when can I cancel?" logic
2. **Multiple client types**: React frontend, Blazor frontend, API tests
3. **Long-lived API**: Designed for 5+ years of evolution

### What We'll Build

Following the article's pragmatic approach:

```json
{
  "status": "SUCCESS",
  "day": "2026-12-25",
  "slotId": 12345,
  "links": [
    {
      "href": "https://localhost:5000/admin/day-allocations?day=2026-12-25&deptIdHex=aaa...",
      "rel": "view-allocations",
      "method": "GET"
    },
    {
      "href": "https://localhost:5000/requests/day/12345/cancel",
      "rel": "cancel",
      "method": "DELETE"
    }
  ]
}
```

**Key principles:**

- Links based on resource state (only show "cancel" if slot is `HELD`)
- Use ASP.NET Core's `LinkGenerator` for type-safe URL generation
- Simple JSON format (not HAL/JSON:API) for lightweight implementation

---

## Phase 1: Foundation (Core Infrastructure - Functional Style)

### 1.1 Create HATEOAS Domain Models with LanguageExt

**File:** `src/Api/Hypermedia/Link.cs`

```csharp
using LanguageExt;
using static LanguageExt.Prelude;

namespace VacationApi.Hypermedia;

/// <summary>
/// Represents a hypermedia link in HATEOAS responses (immutable)
/// EN: Uses smart constructor pattern for validation
/// ES: Usa patrón de constructor inteligente para validación
/// </summary>
public record Link
{
    public string Href { get; init; }
    public string Rel { get; init; }
    public string Method { get; init; }

    // Private constructor forces use of smart constructor
    private Link(string href, string rel, string method)
    {
        Href = href;
        Rel = rel;
        Method = method;
    }

    /// <summary>
    /// Smart constructor: Creates a Link with validation
    /// Returns Either<Error, Link> for Railway Oriented Programming
    /// </summary>
    public static Either<Error, Link> Create(string href, string rel, string method) =>
        from validHref in ValidateHref(href)
        from validRel in ValidateRel(rel)
        from validMethod in ValidateMethod(method)
        select new Link(validHref, validRel, validMethod);

    /// <summary>
    /// Unsafe constructor for cases where validation was already done
    /// Use only when href, rel, method are guaranteed to be valid
    /// </summary>
    public static Link CreateUnsafe(string href, string rel, string method) =>
        new(href, rel, method);

    private static Either<Error, string> ValidateHref(string href) =>
        string.IsNullOrWhiteSpace(href)
            ? Left(Error.New("Link href cannot be empty"))
            : Uri.TryCreate(href, UriKind.Absolute, out _)
                ? Right(href)
                : Left(Error.New($"Invalid URI: {href}"));

    private static Either<Error, string> ValidateRel(string rel) =>
        string.IsNullOrWhiteSpace(rel)
            ? Left(Error.New("Link rel cannot be empty"))
            : Right(rel);

    private static Either<Error, string> ValidateMethod(string method) =>
        method switch
        {
            "GET" or "POST" or "PUT" or "DELETE" or "PATCH" => Right(method),
            _ => Left(Error.New($"Invalid HTTP method: {method}"))
        };
}
```

**File:** `src/Api/Hypermedia/IHypermediaResource.cs`

```csharp
using LanguageExt;

namespace VacationApi.Hypermedia;

/// <summary>
/// Marker interface for DTOs that support hypermedia links
/// Uses Seq<Link> (immutable sequence from LanguageExt) instead of List
/// </summary>
public interface IHypermediaResource
{
    Seq<Link> Links { get; init; }
}
```

**File:** `src/Api/Hypermedia/LinkRelationship.cs`

```csharp
namespace VacationApi.Hypermedia;

/// <summary>
/// Standard link relationship types for vacation allocation API
/// Prevents typos and provides type-safe constants
/// </summary>
public static class LinkRelationship
{
    public const string Self = "self";
    public const string Cancel = "cancel";
    public const string CancelWeek = "cancel-week";
    public const string ViewAllocations = "view-allocations";
    public const string AllocateDay = "allocate-day";
    public const string AllocateWeek = "allocate-week";
    public const string CheckDuplicates = "check-duplicates";
    public const string CheckConstraints = "check-constraints";
    public const string Bootstrap = "bootstrap";
    public const string AuditTrail = "audit-trail";
}
```

---

### 1.2 Create Functional Link Generator Service

**File:** `src/Api/Hypermedia/VacationLinkGenerator.cs`

```csharp
using LanguageExt;
using static LanguageExt.Prelude;
using Microsoft.AspNetCore.Routing;

namespace VacationApi.Hypermedia;

/// <summary>
/// Generates hypermedia links for vacation allocation resources
/// EN: Functional approach using Either<Error, T> and Option<Link>
/// ES: Enfoque funcional usando Either<Error, T> y Option<Link>
/// </summary>
public class VacationLinkGenerator
{
    private readonly LinkGenerator _linkGenerator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VacationLinkGenerator(
        LinkGenerator linkGenerator,
        IHttpContextAccessor httpContextAccessor)
    {
        _linkGenerator = linkGenerator;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Generate links for a day allocation response
    /// Returns Seq<Link> (immutable sequence)
    /// </summary>
    public Seq<Link> GenerateDayAllocationLinks(
        string status,
        string day,
        Option<long> slotId,
        string deptIdHex)
    {
        var httpContext = _httpContextAccessor.HttpContext!;

        // Build links functionally using sequence operations
        var links = Seq<Link>.Empty;

        // Self link (always present)
        links = links.Add(
            Link.CreateUnsafe(
                href: httpContext.Request.GetEncodedUrl(),
                rel: LinkRelationship.Self,
                method: "POST"
            )
        );

        // Conditional links based on state
        links = links.Append(
            GenerateViewAllocationsLink(httpContext, day, deptIdHex)
        ).Append(
            GenerateCancelLinkIfSuccess(httpContext, status, slotId)
        ).Append(
            GenerateAllocateDayLink(httpContext)
        ).Append(
            GenerateAllocateWeekLink(httpContext)
        );

        return links.Filter(link => link != null);  // Remove None values
    }

    /// <summary>
    /// Generate links for week allocation response
    /// Uses functional composition with Option<Link>
    /// </summary>
    public Seq<Link> GenerateWeekAllocationLinks(
        string status,
        string startDay,
        Option<Seq<DaySlotInfo>> slots,
        string deptIdHex) =>
            from ctx in GetHttpContext()
            let selfLink = CreateSelfLink(ctx, "POST")
            let cancelLink = GenerateCancelWeekLinkIfSuccess(ctx, status, startDay)
            let viewLinks = slots.Match(
                Some: slotSeq => GenerateViewLinksForDays(ctx, slotSeq, deptIdHex),
                None: () => Seq<Option<Link>>.Empty
            )
            select Seq1(selfLink)
                .Append(cancelLink)
                .Append(viewLinks)
                .Somes()  // Filter out None values, keep only Some
                .ToSeq();

    /// <summary>
    /// Generate links for day allocations query response
    /// Demonstrates Railway Oriented Programming with Either
    /// </summary>
    public Either<Error, Seq<Link>> GenerateDayAllocationsQueryLinksEither(
        string day,
        string deptIdHex,
        int count,
        int maxSlots) =>
            from ctx in GetHttpContextEither()
            from selfLink in CreateSelfLinkEither(ctx, "GET")
            let allocateLink = count < maxSlots
                ? GenerateAllocateDayLinkOption(ctx)
                : None
            from duplicatesLink in GenerateCheckDuplicatesLinkEither(ctx, deptIdHex)
            select Seq(selfLink)
                .Append(allocateLink.ToSeq())
                .Add(duplicatesLink);

    // Alternatively, simpler version without Either (for cases where failures are unlikely)
    public Seq<Link> GenerateDayAllocationsQueryLinks(
        string day,
        string deptIdHex,
        int count,
        int maxSlots)
    {
        var ctx = _httpContextAccessor.HttpContext!;

        var links = Seq(
            CreateSelfLink(ctx, "GET")
        );

        // Conditional allocate link
        if (count < maxSlots)
        {
            links = links.Append(GenerateAllocateDayLinkOption(ctx));
        }

        // Admin links
        links = links.Append(
            GenerateCheckDuplicatesLinkOption(ctx, deptIdHex)
        );

        return links.Somes();  // Remove None values
    }

    /// <summary>
    /// Generate links for system stats response
    /// Shows conditional link based on state (bootstrap only if empty)
    /// </summary>
    public Seq<Link> GenerateSystemStatsLinks(SlotStatsResponse slotStats)
    {
        var ctx = _httpContextAccessor.HttpContext!;

        return Seq(CreateSelfLink(ctx, "GET"))
            .Append(
                slotStats.Total == 0
                    ? GenerateBootstrapLinkOption(ctx)
                    : None
            )
            .Append(GenerateCheckConstraintsLinkOption(ctx))
            .Append(GenerateCheckDuplicatesLinkOption(ctx, null))
            .Somes();
    }

    // ========== Private Helper Methods (Pure Functions) ==========

    /// <summary>
    /// Get HTTP context wrapped in Option (returns None if null)
    /// </summary>
    private Option<HttpContext> GetHttpContext() =>
        Optional(_httpContextAccessor.HttpContext);

    /// <summary>
    /// Get HTTP context wrapped in Either (returns Error if null)
    /// </summary>
    private Either<Error, HttpContext> GetHttpContextEither() =>
        _httpContextAccessor.HttpContext != null
            ? Right<Error, HttpContext>(_httpContextAccessor.HttpContext)
            : Left<Error, HttpContext>(Error.New("HttpContext is null"));

    /// <summary>
    /// Create self link (always succeeds, so returns Link directly)
    /// </summary>
    private Link CreateSelfLink(HttpContext ctx, string method) =>
        Link.CreateUnsafe(
            href: ctx.Request.GetEncodedUrl(),
            rel: LinkRelationship.Self,
            method: method
        );

    /// <summary>
    /// Create self link with Either for ROP
    /// </summary>
    private Either<Error, Link> CreateSelfLinkEither(HttpContext ctx, string method) =>
        Link.Create(
            href: ctx.Request.GetEncodedUrl(),
            rel: LinkRelationship.Self,
            method: method
        );

    /// <summary>
    /// Generate view allocations link (returns Option<Link>)
    /// </summary>
    private Option<Link> GenerateViewAllocationsLink(
        HttpContext ctx,
        string day,
        string deptIdHex) =>
            from url in Optional(_linkGenerator.GetUriByAction(
                ctx,
                action: nameof(AdminHREndpoints.GetDayAllocations),
                values: new { day, deptIdHex }
            ))
            select Link.CreateUnsafe(url, LinkRelationship.ViewAllocations, "GET");

    /// <summary>
    /// Generate cancel link only if status is SUCCESS and slotId is present
    /// Demonstrates functional conditional logic
    /// </summary>
    private Option<Link> GenerateCancelLinkIfSuccess(
        HttpContext ctx,
        string status,
        Option<long> slotId) =>
            status == "SUCCESS"
                ? from id in slotId
                  from url in Optional(_linkGenerator.GetUriByAction(
                      ctx,
                      action: nameof(VacationEndpoints.CancelDayAllocation),
                      values: new { slotId = id }
                  ))
                  select Link.CreateUnsafe(url, LinkRelationship.Cancel, "DELETE")
                : None;

    /// <summary>
    /// Generate cancel week link (conditional)
    /// </summary>
    private Option<Link> GenerateCancelWeekLinkIfSuccess(
        HttpContext ctx,
        string status,
        string startDay) =>
            status == "SUCCESS"
                ? from url in Optional(_linkGenerator.GetUriByAction(
                      ctx,
                      action: nameof(VacationEndpoints.CancelWeekAllocation),
                      values: new { startDay }
                  ))
                  select Link.CreateUnsafe(url, LinkRelationship.CancelWeek, "DELETE")
                : None;

    /// <summary>
    /// Generate allocate day link (always available)
    /// </summary>
    private Option<Link> GenerateAllocateDayLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(VacationEndpoints.AllocateDay)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.AllocateDay, "POST");

    private Option<Link> GenerateAllocateDayLinkOption(HttpContext ctx) =>
        GenerateAllocateDayLink(ctx);

    /// <summary>
    /// Generate allocate week link
    /// </summary>
    private Option<Link> GenerateAllocateWeekLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(VacationEndpoints.AllocateWeek)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.AllocateWeek, "POST");

    /// <summary>
    /// Generate view links for multiple days (functional loop replacement)
    /// </summary>
    private Seq<Option<Link>> GenerateViewLinksForDays(
        HttpContext ctx,
        Seq<DaySlotInfo> slots,
        string deptIdHex) =>
            slots.Map(slot =>
                from url in Optional(_linkGenerator.GetUriByAction(
                    ctx,
                    action: nameof(AdminHREndpoints.GetDayAllocations),
                    values: new { day = slot.Day, deptIdHex }
                ))
                select Link.CreateUnsafe(url, $"view-day-{slot.Day}", "GET")
            );

    /// <summary>
    /// Generate check duplicates link (Option version)
    /// </summary>
    private Option<Link> GenerateCheckDuplicatesLinkOption(
        HttpContext ctx,
        string? deptIdHex) =>
            from url in Optional(_linkGenerator.GetUriByAction(
                ctx,
                action: nameof(AdminEndpoints.CheckDuplicates),
                values: deptIdHex != null ? new { deptIdHex } : null
            ))
            select Link.CreateUnsafe(url, LinkRelationship.CheckDuplicates, "GET");

    /// <summary>
    /// Generate check duplicates link (Either version for ROP)
    /// </summary>
    private Either<Error, Link> GenerateCheckDuplicatesLinkEither(
        HttpContext ctx,
        string deptIdHex)
    {
        var url = _linkGenerator.GetUriByAction(
            ctx,
            action: nameof(AdminEndpoints.CheckDuplicates),
            values: new { deptIdHex }
        );

        return url != null
            ? Link.Create(url, LinkRelationship.CheckDuplicates, "GET")
            : Left(Error.New("Failed to generate check duplicates URL"));
    }

    /// <summary>
    /// Generate check constraints link
    /// </summary>
    private Option<Link> GenerateCheckConstraintsLinkOption(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(AdminEndpoints.CheckConstraints)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.CheckConstraints, "GET");

    /// <summary>
    /// Generate bootstrap link (only available when DB is empty)
    /// </summary>
    private Option<Link> GenerateBootstrapLinkOption(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(AdminEndpoints.Bootstrap)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.Bootstrap, "POST");
}
```

**Key Functional Programming Features:**

1. **Option<Link>** - Conditional links use `Option<T>` instead of `null` checks
2. **Seq<Link>** - Immutable sequence from LanguageExt (no `List<T>`)
3. **LINQ Comprehension Syntax** - `from...in...select` for monadic composition
4. **Pure Functions** - All helper methods are side-effect free
5. **Composable** - Link generation methods can be easily combined
6. **Type-Safe** - `LinkRelationship` constants prevent typos
7. **Railway Oriented Programming** - `Either<Error, T>` for explicit error handling (see `GenerateDayAllocationsQueryLinksEither`)

---
---

### 1.3 Register Service in DI Container

**File:** `src/Api/Configuration/ServiceConfiguration.cs`

Add to `ConfigureServices`:

```csharp
// HATEOAS support
services.AddHttpContextAccessor(); // Required for LinkGenerator
services.AddSingleton<VacationLinkGenerator>();
```

---

### 1.4 Fluent Link Builder (Optional - Advanced Functional Pattern)

For more complex link generation scenarios, we can implement a fluent builder:

**File:** `src/Api/Hypermedia/LinkBuilder.cs`

```csharp
using LanguageExt;
using static LanguageExt.Prelude;

namespace VacationApi.Hypermedia;

/// <summary>
/// Fluent builder for creating hypermedia links functionally
/// Demonstrates advanced functional patterns with LanguageExt
/// </summary>
public record LinkBuilder
{
    private readonly Seq<Link> _links;

    private LinkBuilder(Seq<Link> links)
    {
        _links = links;
    }

    /// <summary>
    /// Start building links (empty sequence)
    /// </summary>
    public static LinkBuilder Empty => new(Seq<Link>.Empty);

    /// <summary>
    /// Start with a self link
    /// </summary>
    public static LinkBuilder WithSelf(HttpContext ctx, string method) =>
        Empty.AddLink(Link.CreateUnsafe(
            ctx.Request.GetEncodedUrl(),
            LinkRelationship.Self,
            method
        ));

    /// <summary>
    /// Add a link unconditionally
    /// </summary>
    public LinkBuilder AddLink(Link link) =>
        new(_links.Add(link));

    /// <summary>
    /// Add a link conditionally (functional if-then)
    /// </summary>
    public LinkBuilder AddLinkIf(bool condition, Func<Link> createLink) =>
        condition ? AddLink(createLink()) : this;

    /// <summary>
    /// Add link from Option (only if Some)
    /// </summary>
    public LinkBuilder AddLinkOption(Option<Link> linkOption) =>
        linkOption.Match(
            Some: link => AddLink(link),
            None: () => this
        );

    /// <summary>
    /// Add multiple links from Option sequence
    /// </summary>
    public LinkBuilder AddLinksOptions(Seq<Option<Link>> linkOptions) =>
        new(_links.Append(linkOptions.Somes()));

    /// <summary>
    /// Add link from Either (only if Right, log error if Left)
    /// </summary>
    public LinkBuilder AddLinkEither(
        Either<Error, Link> linkEither,
        Action<Error>? onError = null) =>
            linkEither.Match(
                Right: link => AddLink(link),
                Left: error =>
                {
                    onError?.Invoke(error);
                    return this;
                }
            );

    /// <summary>
    /// Build final immutable sequence of links
    /// </summary>
    public Seq<Link> Build() => _links;

    /// <summary>
    /// Build and execute a side effect (e.g., logging)
    /// </summary>
    public Seq<Link> BuildWith(Action<Seq<Link>> effect)
    {
        effect(_links);
        return _links;
    }
}
```

**Usage Example:**

```csharp
public Seq<Link> GenerateDayAllocationLinks(
    string status,
    string day,
    Option<long> slotId,
    string deptIdHex)
{
    var ctx = _httpContextAccessor.HttpContext!;

    return LinkBuilder
        .WithSelf(ctx, "POST")
        .AddLinkOption(GenerateViewAllocationsLink(ctx, day, deptIdHex))
        .AddLinkIf(
            status == "SUCCESS" && slotId.IsSome,
            () => GenerateCancelLink(ctx, slotId.IfNone(0))
        )
        .AddLinkOption(GenerateAllocateDayLink(ctx))
        .AddLinkOption(GenerateAllocateWeekLink(ctx))
        .Build();
}
```

**Decision:** The **standard** `VacationLinkGenerator` (Section 1.2) is recommended for initial implementation. This fluent builder is optional for teams that prefer method-chaining style or have complex conditional link scenarios.

---

## Phase 2: Refactor DTOs to Support Hypermedia

### 2.1 Create New Hypermedia-Enabled Response DTOs

**File:** `src/Api/Models/DTOs.cs`

Add new response types that include links:

```csharp
/// <summary>
/// EN: HATEOAS-enabled response for day allocation request
/// ES: Respuesta habilitada con HATEOAS para solicitud de asignación de día
/// </summary>
public record DayResponseWithLinks(
    string Status,
    string Day,
    Option<long> SlotId,
    Seq<Link> Links) : IHypermediaResource;

/// <summary>
/// EN: HATEOAS-enabled response for week allocation request
/// ES: Respuesta habilitada con HATEOAS para solicitud de asignación de semana
/// </summary>
public record WeekResponseWithLinks(
    string Status,
    string StartDay,
    Option<Seq<DaySlotInfo>> Slots,
    Seq<Link> Links) : IHypermediaResource;

/// <summary>
/// EN: HATEOAS-enabled response for day allocations query
/// ES: Respuesta habilitada con HATEOAS para consulta de asignaciones diarias
/// </summary>
public record DayAllocationsResponseWithLinks(
    string Day,
    string DeptIdHex,
    int Count,
    int MaxSlots,
    List<DayAllocationSlotResponse> Slots,
    List<Link>? Links = null) : IHypermediaResource
{
    public List<Link> Links { get; init; } = Links ?? new List<Link>();
}

/// <summary>
/// EN: HATEOAS-enabled response for system stats
/// ES: Respuesta habilitada con HATEOAS para estadísticas del sistema
/// </summary>
public record SystemStatsResponseWithLinks(
    SlotStatsResponse Slots,
    AuditStatsResponse Audit,
    List<Link>? Links = null) : IHypermediaResource
{
    public List<Link> Links { get; init; } = Links ?? new List<Link>();
}
```

---

### 2.2 Update Mappers to Include Link Generation

**File:** `src/Api/Mappers/VacationMappers.cs`

Add extension methods for hypermedia conversion:

```csharp
using LanguageExt;
using static LanguageExt.Prelude;

```csharp
public static class HypermediaMappers
{
    /// <summary>
    /// Convert standard day response to HATEOAS-enabled response
    /// </summary>
    public static DayResponseWithLinks ToHypermedia(
        this DayResponse response,
        VacationLinkGenerator linkGenerator,
        string deptIdHex)
    {
        var links = linkGenerator.GenerateDayAllocationLinks(
            response.Status,
            response.Day,
            Optional(response.SlotId),
            deptIdHex
        );

        return new DayResponseWithLinks(
            Status: response.Status,
            Day: response.Day,
            SlotId: Optional(response.SlotId),
            Links: links
        );
    }

    /// <summary>
    /// Convert standard week response to HATEOAS-enabled response
    /// </summary>
    public static WeekResponseWithLinks ToHypermedia(
        this WeekResponse response,
        VacationLinkGenerator linkGenerator,
        string deptIdHex)
    {
        var links = linkGenerator.GenerateWeekAllocationLinks(
            response.Status,
            response.StartDay,
            response.Slots,
            deptIdHex
        );

        return new WeekResponseWithLinks(
            Status: response.Status,
            StartDay: response.StartDay,
            Slots: response.Slots,
            Links: links
        );
    }

    /// <summary>
    /// Convert day allocations response to HATEOAS-enabled version
    /// </summary>
    public static DayAllocationsResponseWithLinks ToHypermedia(
        this DayAllocationsResponse response,
        VacationLinkGenerator linkGenerator)
    {
        var links = linkGenerator.GenerateDayAllocationsQueryLinks(
            response.Day,
            response.DeptIdHex,
            response.Count,
            response.MaxSlots
        );

        return new DayAllocationsResponseWithLinks(
            Day: response.Day,
            DeptIdHex: response.DeptIdHex,
            Count: response.Count,
            MaxSlots: response.MaxSlots,
            Slots: response.Slots,
            Links: links
        );
    }

    /// <summary>
    /// Convert system stats response to HATEOAS-enabled version
    /// </summary>
    public static SystemStatsResponseWithLinks ToHypermedia(
        this SystemStatsResponse response,
        VacationLinkGenerator linkGenerator)
    {
        var links = linkGenerator.GenerateSystemStatsLinks(response.Slots);

        return new SystemStatsResponseWithLinks(
            Slots: response.Slots,
            Audit: response.Audit,
            Links: links
        );
    }
}
```

---

## Phase 3: Update Endpoints to Return Hypermedia

### 3.1 Update Vacation Endpoints

**File:** `src/Api/Endpoints/VacationEndpoints.cs`

Modify endpoints to use HATEOAS-enabled responses:

```csharp
// Before
app.MapPost("/requests/day", async (
    [FromBody] DayRequest request,
    [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey,
    [FromServices] ICommandHandler<AllocateDayCommand, AllocationResult> handler) =>
{
    // ... handler logic ...
    return Results.Ok(new DayResponse(result.Status, request.Day, result.SlotId));
});

// After
app.MapPost("/requests/day", async (
    [FromBody] DayRequest request,
    [FromHeader(Name = "X-Idempotency-Key")] string? idempotencyKey,
    [FromServices] ICommandHandler<AllocateDayCommand, AllocationResult> handler,
    [FromServices] VacationLinkGenerator linkGenerator) =>
{
    // ... handler logic ...
    var response = new DayResponse(result.Status, request.Day, result.SlotId);
    var hypermediaResponse = response.ToHypermedia(linkGenerator, request.DeptIdHex);
    return Results.Ok(hypermediaResponse);
})
.WithName(nameof(AllocateDay)) // Required for LinkGenerator
.Produces<DayResponseWithLinks>(StatusCodes.Status200OK);
```

### 3.2 Update Admin/HR Endpoints

Similar pattern for:

- `GetDayAllocations`
- `GetSystemStats`
- `CheckDuplicates`
- `CheckConstraints`

---

## Phase 4: Testing Strategy

### 4.1 Update Integration Tests

**File:** `tests/IntegrationTests/HateoasTests.cs`

```csharp
[Fact]
public async Task AllocateDay_Success_ReturnsLinksIncludingCancel()
{
    // Arrange
    var request = new DayRequest(
        PeriodIdHex: "period123",
        DeptIdHex: "dept456",
        EmployeeIdHex: "emp789",
        Day: "2026-12-25"
    );

    // Act
    var response = await _client.PostAsJsonAsync("/requests/day", request);
    var result = await response.Content.ReadFromJsonAsync<DayResponseWithLinks>();

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.OK);
    result!.Status.Should().Be("SUCCESS");
    result.Links.Should().NotBeEmpty();
    result.Links.Should().Contain(l => l.Rel == "self");
    result.Links.Should().Contain(l => l.Rel == "cancel" && l.Method == "DELETE");
    result.Links.Should().Contain(l => l.Rel == "view-allocations" && l.Method == "GET");
}

[Fact]
public async Task AllocateDay_Full_DoesNotIncludeCancelLink()
{
    // Arrange - fill all 3 slots
    await FillAllSlotsForDay("2026-12-25", "dept456");

    var request = new DayRequest(
        PeriodIdHex: "period123",
        DeptIdHex: "dept456",
        EmployeeIdHex: "emp999",
        Day: "2026-12-25"
    );

    // Act
    var response = await _client.PostAsJsonAsync("/requests/day", request);
    var result = await response.Content.ReadFromJsonAsync<DayResponseWithLinks>();

    // Assert
    result!.Status.Should().Be("FULL");
    result.Links.Should().NotContain(l => l.Rel == "cancel"); // No cancel link when FULL
    result.Links.Should().Contain(l => l.Rel == "allocate-day"); // Can try again
}
```

### 4.2 Update Unit Tests

Test `VacationLinkGenerator` in isolation:

```csharp
[Theory]
[InlineData("SUCCESS", true)]  // Should include cancel link
[InlineData("FULL", false)]     // Should NOT include cancel link
public void GenerateDayAllocationLinks_ConditionallyIncludesCancelLink(
    string status,
    bool shouldIncludeCancel)
{
    // Arrange
    var linkGenerator = CreateLinkGenerator();
    long? slotId = status == "SUCCESS" ? 12345 : null;

    // Act
    var links = linkGenerator.GenerateDayAllocationLinks(
        status, "2026-12-25", slotId, "dept456"
    );

    // Assert
    if (shouldIncludeCancel)
    {
        links.Should().Contain(l => l.Rel == "cancel");
    }
    else
    {
        links.Should().NotContain(l => l.Rel == "cancel");
    }
}
```

---

## Phase 5: Documentation Updates

### 5.1 Update OpenAPI Specification

**File:** `piloto-Net/api-specification.json`

Update response schemas to include `links` array:

```json
{
  "DayResponseWithLinks": {
    "type": "object",
    "required": ["status", "day", "links"],
    "properties": {
      "status": {
        "type": "string",
        "enum": ["SUCCESS", "FULL"],
        "example": "SUCCESS"
      },
      "day": {
        "type": "string",
        "format": "date",
        "example": "2026-12-25"
      },
      "slotId": {
        "type": "integer",
        "format": "int64",
        "nullable": true,
        "example": 12345
      },
      "links": {
        "type": "array",
        "items": {
          "$ref": "#/components/schemas/Link"
        }
      }
    }
  },
  "Link": {
    "type": "object",
    "required": ["href", "rel", "method"],
    "properties": {
      "href": {
        "type": "string",
        "format": "uri",
        "example": "https://localhost:5000/requests/day/12345/cancel"
      },
      "rel": {
        "type": "string",
        "example": "cancel",
        "description": "Link relationship (self, cancel, view-allocations, etc.)"
      },
      "method": {
        "type": "string",
        "enum": ["GET", "POST", "PUT", "DELETE", "PATCH"],
        "example": "DELETE"
      }
    }
  }
}
```

### 5.2 Update .http Examples

**File:** `piloto-Net/api-requests.http`

Update examples to show hypermedia responses:

```http
### Allocate a day - SUCCESS with HATEOAS links
POST https://localhost:5000/requests/day
Content-Type: application/json
X-Idempotency-Key: request-day-123

{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2026-12-25"
}

### Expected Response (200 OK):
# {
#   "status": "SUCCESS",
#   "day": "2026-12-25",
#   "slotId": 12345,
#   "links": [
#     {
#       "href": "https://localhost:5000/requests/day",
#       "rel": "self",
#       "method": "POST"
#     },
#     {
#       "href": "https://localhost:5000/admin/day-allocations?day=2026-12-25&deptIdHex=bbb...",
#       "rel": "view-allocations",
#       "method": "GET"
#     },
#     {
#       "href": "https://localhost:5000/requests/day/12345/cancel",
#       "rel": "cancel",
#       "method": "DELETE"
#     },
#     {
#       "href": "https://localhost:5000/requests/day",
#       "rel": "allocate-day",
#       "method": "POST"
#     },
#     {
#       "href": "https://localhost:5000/requests/week",
#       "rel": "allocate-week",
#       "method": "POST"
#     }
#   ]
# }
```

### 5.3 Create HATEOAS Guide

**File:** `docs/en/guides/HATEOAS_GUIDE.md`

Document:

- What is HATEOAS and why we use it
- How to consume hypermedia responses in clients
- Link relationship types (`rel` values) reference
- State-based link presence rules
- Migration guide from non-hypermedia responses

---

## Phase 6: Create ADR-032

**File:** `docs/en/adr/032-adopt-hateoas-pattern.md`

Document the architectural decision (see next section).

---

## Implementation Timeline

### Week 1: Foundation

- Day 1-2: Implement `Link`, `IHypermediaResource`, `VacationLinkGenerator`
- Day 3: Register services in DI container
- Day 4-5: Write unit tests for `VacationLinkGenerator`

### Week 2: DTO Refactoring

- Day 1-2: Create `*WithLinks` response DTOs
- Day 3: Implement `HypermediaMappers`
- Day 4-5: Update vacation endpoints

### Week 3: Remaining Endpoints & Tests

- Day 1-2: Update admin/HR endpoints
- Day 3-4: Write integration tests
- Day 5: Update existing tests to handle new response format

### Week 4: Documentation & Polish

- Day 1-2: Update OpenAPI spec
- Day 3: Update .http examples
- Day 4: Write HATEOAS guide
- Day 5: Create ADR-032, final review

---

## Backward Compatibility Strategy

### Option A: Dual Endpoints (Recommended)

Keep existing endpoints, add new `/v2/` endpoints with HATEOAS:

```
/requests/day         → Legacy (no links)
/v2/requests/day      → HATEOAS-enabled
```

**Pros:** Zero breaking changes, gradual migration
**Cons:** More maintenance overhead

### Option B: Content Negotiation

Use `Accept` header to determine response format:

```
Accept: application/json             → Legacy format
Accept: application/vnd.api+json     → HATEOAS format
```

**Pros:** Single endpoint
**Cons:** More complex, non-standard header usage

### Option C: Query Parameter

Add `?include=links` query parameter:

```
/requests/day                  → Legacy (no links)
/requests/day?include=links    → HATEOAS-enabled
```

**Pros:** Simple, discoverable
**Cons:** Pollutes query string

**Recommendation:** Start with **Option C** (query parameter) for simplicity, migrate to **Option A** (versioned endpoints) if HATEOAS becomes default.

---

## Success Criteria

✅ **Functional:**

- All allocation endpoints return hypermedia links
- Links are conditional based on resource state
- Frontend can navigate API using links only (no hardcoded URLs)

✅ **Quality:**

- 100% test coverage for `VacationLinkGenerator`
- Integration tests verify link correctness
- No performance regression (hypermedia adds <5ms)

✅ **Documentation:**

- OpenAPI spec reflects new response schemas
- .http examples show hypermedia responses
- HATEOAS guide explains usage patterns
- ADR-032 documents architectural decision

---

## Functional Programming Benefits

This HATEOAS implementation leverages **LanguageExt** functional programming patterns for improved type safety, composability, and maintainability.

### Type Safety

- **Option<long> instead of long?** - No `NullReferenceException`, explicit handling of absence with `Some`/`None`
- **Either<Error, T>** - Explicit error handling in type system, no hidden exceptions, forced handling of `Left`/`Right`
- **Seq<T>** - Immutable collections, thread-safe by default, no concurrent modification exceptions

### Composability

- **LINQ Comprehension Syntax** - Chain operations naturally with `from...in...select`
- **Monadic Bind/Map** - Transform values inside containers without manual unwrapping
- **Fluent LinkBuilder** - Compose complex link sets declaratively with method chaining

### Testability

- **Pure Functions** - Same inputs always produce same outputs, no hidden state changes
- **Deterministic Behavior** - No race conditions or timing-dependent bugs
- **Clear Contracts** - Function signatures tell the complete story of inputs and outputs

### Maintainability

- **Explicit Error Paths** - `Left` vs `Right` in `Either` forces handling all error cases
- **Type System Enforcement** - Compiler ensures `None` cases are handled, prevents runtime crashes
- **Immutability** - No accidental state mutations, easier to reason about code flow

### Example Comparison

**Imperative (traditional approach):**

```csharp
public List<Link> GenerateLinks(string status, long? slotId)
{
    var links = new List<Link>();  // Mutable list

    if (slotId.HasValue && status == "SUCCESS")  // Nullable check
    {
        var url = _linkGenerator.GetUriByAction(...);
        if (url != null)  // Another null check
        {
            links.Add(new Link(url, "cancel", "DELETE"));
        }
    }

    return links;  // Caller can mutate this list
}
```

**Functional (with LanguageExt):**

```csharp
public Seq<Link> GenerateLinks(string status, Option<long> slotId) =>
    Seq<Link>.Empty
        .Append(
            status == "SUCCESS"
                ? from id in slotId                                    // Monadic unwrap
                  from url in Optional(_linkGenerator.GetUriByAction(...))
                  select Link.CreateUnsafe(url, LinkRelationship.Cancel, "DELETE")
                : None                                                  // Explicit absence
        )
        .Somes();  // Filter out None values, return immutable Seq

```

**Benefits demonstrated:**

- ✅ No nullability checks (`Option` monad handles it)
- ✅ No mutable lists (`Seq` is immutable)
- ✅ Composable with LINQ (declarative flow)
- ✅ Type-safe constants (`LinkRelationship`)
- ✅ Explicit filtering (`Somes()` removes `None` values)

---

## Risks & Mitigation

| Risk | Impact | Mitigation |
|------|--------|------------|
| **Performance overhead** | Links add ~500 bytes per response | Use conditional generation, cache LinkGenerator results |
| **Breaking changes for existing clients** | High | Use backward compatibility strategy (query param) |
| **Complex link generation logic** | Medium | Extensive unit tests, clear separation of concerns |
| **Frontend doesn't use links** | Low | Provide examples, update React/Blazor clients |

---

## References

- [90% of APIs are not RESTful](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters) - Inspiration for pragmatic approach
- [Richardson Maturity Model](https://martinfowler.com/articles/richardsonMaturityModel.html) - REST maturity levels
- [ASP.NET Core LinkGenerator](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing#generate-urls) - Official docs
- [HATEOAS Wikipedia](https://en.wikipedia.org/wiki/HATEOAS) - Background reading
- [LanguageExt Documentation](https://github.com/louthy/language-ext) - Functional programming library for C#
- [Railway Oriented Programming](https://fsharpforfunandprofit.com/rop/) - Error handling with Either<L,R>
- [Option Type Pattern](https://en.wikipedia.org/wiki/Option_type) - Explicit absence handling without null

---

## Next Steps

After this plan is approved:

1. Create ADR-032 (architectural decision record)
2. Implement Phase 1 (foundation)
3. Incremental implementation with PR reviews
4. Update frontend clients (React/Blazor) to consume links
5. Monitor adoption metrics

---

**Plan Status:** Ready for review
**Estimated Effort:** 4 weeks (1 developer)
**Priority:** Medium (enhances API quality, not blocking)
