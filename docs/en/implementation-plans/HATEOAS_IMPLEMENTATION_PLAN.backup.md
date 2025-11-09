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
using Microsoft.AspNetCore.Routing;

namespace VacationApi.Hypermedia;

/// <summary>
/// Generates hypermedia links for vacation allocation resources
/// Uses ASP.NET Core's LinkGenerator for type-safe URL generation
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
    /// </summary>
    public List<Link> GenerateDayAllocationLinks(
        string status,
        string day,
        long? slotId,
        string deptIdHex)
    {
        var links = new List<Link>();
        var httpContext = _httpContextAccessor.HttpContext!;

        // Self link (always present)
        links.Add(new Link(
            Href: httpContext.Request.GetEncodedUrl(),
            Rel: "self",
            Method: "POST"
        ));

        if (status == "SUCCESS" && slotId.HasValue)
        {
            // View day allocations
            var viewUrl = _linkGenerator.GetUriByAction(
                httpContext,
                action: nameof(AdminHREndpoints.GetDayAllocations),
                values: new { day, deptIdHex }
            );

            if (viewUrl != null)
            {
                links.Add(new Link(
                    Href: viewUrl,
                    Rel: "view-allocations",
                    Method: "GET"
                ));
            }

            // Cancel allocation (only if slot is HELD or within cancellation window)
            var cancelUrl = _linkGenerator.GetUriByAction(
                httpContext,
                action: nameof(VacationEndpoints.CancelDayAllocation),
                values: new { slotId }
            );

            if (cancelUrl != null)
            {
                links.Add(new Link(
                    Href: cancelUrl,
                    Rel: "cancel",
                    Method: "DELETE"
                ));
            }
        }

        // Allocate another day (always available)
        var allocateUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(VacationEndpoints.AllocateDay)
        );

        if (allocateUrl != null)
        {
            links.Add(new Link(
                Href: allocateUrl,
                Rel: "allocate-day",
                Method: "POST"
            ));
        }

        // Allocate week
        var allocateWeekUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(VacationEndpoints.AllocateWeek)
        );

        if (allocateWeekUrl != null)
        {
            links.Add(new Link(
                Href: allocateWeekUrl,
                Rel: "allocate-week",
                Method: "POST"
            ));
        }

        return links;
    }

    /// <summary>
    /// Generate links for week allocation response
    /// </summary>
    public List<Link> GenerateWeekAllocationLinks(
        string status,
        string startDay,
        List<DaySlotInfo>? slots,
        string deptIdHex)
    {
        var links = new List<Link>();
        var httpContext = _httpContextAccessor.HttpContext!;

        // Self link
        links.Add(new Link(
            Href: httpContext.Request.GetEncodedUrl(),
            Rel: "self",
            Method: "POST"
        ));

        if (status == "SUCCESS" && slots != null)
        {
            // Cancel entire week
            var cancelWeekUrl = _linkGenerator.GetUriByAction(
                httpContext,
                action: nameof(VacationEndpoints.CancelWeekAllocation),
                values: new { startDay }
            );

            if (cancelWeekUrl != null)
            {
                links.Add(new Link(
                    Href: cancelWeekUrl,
                    Rel: "cancel-week",
                    Method: "DELETE"
                ));
            }

            // View allocations for each day
            foreach (var slot in slots)
            {
                var viewUrl = _linkGenerator.GetUriByAction(
                    httpContext,
                    action: nameof(AdminHREndpoints.GetDayAllocations),
                    values: new { day = slot.Day, deptIdHex }
                );

                if (viewUrl != null)
                {
                    links.Add(new Link(
                        Href: viewUrl,
                        Rel: $"view-day-{slot.Day}",
                        Method: "GET"
                    ));
                }
            }
        }

        return links;
    }

    /// <summary>
    /// Generate links for day allocations query response
    /// </summary>
    public List<Link> GenerateDayAllocationsQueryLinks(
        string day,
        string deptIdHex,
        int count,
        int maxSlots)
    {
        var links = new List<Link>();
        var httpContext = _httpContextAccessor.HttpContext!;

        // Self link
        links.Add(new Link(
            Href: httpContext.Request.GetEncodedUrl(),
            Rel: "self",
            Method: "GET"
        ));

        // Allocate day (only if slots available)
        if (count < maxSlots)
        {
            var allocateUrl = _linkGenerator.GetUriByAction(
                httpContext,
                action: nameof(VacationEndpoints.AllocateDay)
            );

            if (allocateUrl != null)
            {
                links.Add(new Link(
                    Href: allocateUrl,
                    Rel: "allocate-day",
                    Method: "POST"
                ));
            }
        }

        // Check duplicates
        var duplicatesUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(AdminEndpoints.CheckDuplicates),
            values: new { deptIdHex }
        );

        if (duplicatesUrl != null)
        {
            links.Add(new Link(
                Href: duplicatesUrl,
                Rel: "check-duplicates",
                Method: "GET"
            ));
        }

        return links;
    }

    /// <summary>
    /// Generate links for system stats response
    /// </summary>
    public List<Link> GenerateSystemStatsLinks(SlotStatsResponse slotStats)
    {
        var links = new List<Link>();
        var httpContext = _httpContextAccessor.HttpContext!;

        // Self link
        links.Add(new Link(
            Href: httpContext.Request.GetEncodedUrl(),
            Rel: "self",
            Method: "GET"
        ));

        // Bootstrap (only if database is empty)
        if (slotStats.Total == 0)
        {
            var bootstrapUrl = _linkGenerator.GetUriByAction(
                httpContext,
                action: nameof(AdminEndpoints.Bootstrap)
            );

            if (bootstrapUrl != null)
            {
                links.Add(new Link(
                    Href: bootstrapUrl,
                    Rel: "bootstrap",
                    Method: "POST"
                ));
            }
        }

        // Check constraints
        var constraintsUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(AdminEndpoints.CheckConstraints)
        );

        if (constraintsUrl != null)
        {
            links.Add(new Link(
                Href: constraintsUrl,
                Rel: "check-constraints",
                Method: "GET"
            ));
        }

        // Check duplicates
        var duplicatesUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(AdminEndpoints.CheckDuplicates)
        );

        if (duplicatesUrl != null)
        {
            links.Add(new Link(
                Href: duplicatesUrl,
                Rel: "check-duplicates",
                Method: "GET"
            ));
        }

        return links;
    }
}
```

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
    long? SlotId = null,
    List<Link>? Links = null) : IHypermediaResource
{
    public List<Link> Links { get; init; } = Links ?? new List<Link>();
}

/// <summary>
/// EN: HATEOAS-enabled response for week allocation request
/// ES: Respuesta habilitada con HATEOAS para solicitud de asignación de semana
/// </summary>
public record WeekResponseWithLinks(
    string Status,
    string StartDay,
    List<DaySlotInfo>? Slots = null,
    List<Link>? Links = null) : IHypermediaResource
{
    public List<Link> Links { get; init; } = Links ?? new List<Link>();
}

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
            response.SlotId,
            deptIdHex
        );

        return new DayResponseWithLinks(
            Status: response.Status,
            Day: response.Day,
            SlotId: response.SlotId,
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
