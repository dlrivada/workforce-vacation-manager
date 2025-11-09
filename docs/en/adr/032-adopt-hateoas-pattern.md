# ADR-032: Adopt HATEOAS Pattern for RESTful API Maturity

**Status:** Proposed

**Date:** 2025-11-07

**Deciders:** Architecture Team, API Team

**Technical Story:** Enhance piloto-Net REST API to Level 3 maturity by implementing HATEOAS (Hypermedia as the Engine of Application State)

---

## Context

The piloto-Net vacation allocation API currently implements Richardson Maturity Model **Level 2** (Resources + HTTP Verbs):

- ✅ **Level 0**: Single HTTP endpoint (primitive RPC)
- ✅ **Level 1**: Multiple resource-based URLs
- ✅ **Level 2**: HTTP verbs (GET, POST, DELETE) + proper status codes
- ❌ **Level 3**: Hypermedia controls (HATEOAS) - **NOT IMPLEMENTED**

### Current Pain Points

**Problem 1: Hardcoded URLs in Clients**

Clients (React frontend, Blazor frontend, integration tests) hardcode API URLs:

```typescript
// React frontend - hardcoded URLs
const response = await fetch('/requests/day', { method: 'POST', body: ... });
if (response.ok) {
  // Client must know the URL structure to cancel
  await fetch(`/requests/day/${slotId}/cancel`, { method: 'DELETE' });
}
```

**Impact:** API URL changes break all clients simultaneously.

**Problem 2: Business Logic Duplication**

Clients replicate server-side state rules:

```typescript
// React - duplicated business logic
if (slot.status === 'HELD' && !isExpired(slot.heldUntil)) {
  // Show cancel button only if business rules allow it
  showCancelButton = true;
}
```

**Impact:** State transition logic scattered across multiple codebases.

**Problem 3: Limited API Discoverability**

New developers must read documentation to understand available operations:

```bash
# How do I cancel a day allocation?
# How do I view allocations after creating one?
# What endpoints are related to this resource?
```

**Impact:** Steep learning curve, incomplete understanding of API capabilities.

### Forces at Play

- **API Evolution**: Routes may change (e.g., `/requests/day` → `/v2/allocations/day`)
- **Multiple Clients**: React, Blazor, curl, Artillery tests
- **State-Driven Workflows**: Vacation allocations have complex state machines (`AVAILABLE` → `HELD` → `ALLOCATED`)
- **Long-Lived API**: Designed for 5+ years of evolution
- **Performance**: Hypermedia adds response size (~500 bytes per response)
- **Learning Curve**: HATEOAS is unfamiliar to many developers

### Inspiration

This ADR is inspired by [90% of APIs are not RESTful: What You're Missing (and When It Matters)](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters), which advocates for **pragmatic, state-driven HATEOAS** rather than dogmatic implementation.

---

## Decision

Implement **HATEOAS (Hypermedia as the Engine of Application State)** in piloto-Net using a **pragmatic, state-driven approach**:

### 1. Simple JSON Link Format

Use a lightweight link structure (not HAL/JSON:API):

```json
{
  "status": "SUCCESS",
  "day": "2026-12-25",
  "slotId": 12345,
  "links": [
    {
      "href": "https://localhost:5000/requests/day",
      "rel": "self",
      "method": "POST"
    },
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

**Link structure:**
- `href`: Target URI (absolute URL)
- `rel`: Relationship type (self, cancel, view-allocations, etc.)
- `method`: HTTP verb required (GET, POST, DELETE, etc.)

### 2. State-Based Link Inclusion

Links are **conditionally included** based on resource state:

| State | Available Links |
|-------|----------------|
| Day allocated (SUCCESS) | `self`, `cancel`, `view-allocations`, `allocate-day`, `allocate-week` |
| Day full (FULL) | `self`, `allocate-day`, `allocate-week` (no `cancel`) |
| System empty | `bootstrap` (only if no slots exist) |

**Business rule encoding example:**

```csharp
// Only allow cancellation if slot is HELD or within cancellation window
if (status == "SUCCESS" && slotId.HasValue)
{
    links.Add(new Link(
        Href: cancelUrl,
        Rel: "cancel",
        Method: "DELETE"
    ));
}
```

### 3. ASP.NET Core LinkGenerator Integration

Use built-in `LinkGenerator` for type-safe URL generation:

```csharp
public class VacationLinkGenerator
{
    private readonly LinkGenerator _linkGenerator;

    public List<Link> GenerateDayAllocationLinks(...)
    {
        var cancelUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(VacationEndpoints.CancelDayAllocation),
            values: new { slotId }
        );
        // ...
    }
}
```

**Benefits:**
- URLs update automatically when routes change
- Compile-time safety via `nameof()`
- No hardcoded URL strings

### 4. Backward Compatibility

Use **query parameter approach** for gradual adoption:

```
# Legacy response (no links)
POST /requests/day

# HATEOAS-enabled response (with links)
POST /requests/day?include=links
```

Clients can opt-in to hypermedia without breaking existing integrations.

### 5. Scope

**In scope:**
- Day allocation endpoints (`/requests/day`, `/requests/week`)
- Admin query endpoints (`/admin/day-allocations`, `/admin/stats`)
- HR endpoints (`/admin/check-duplicates`, `/admin/check-constraints`)

**Out of scope:**
- Health endpoint (`/health`) - no state transitions
- Metrics endpoint (`/metrics`) - Prometheus format, not JSON

---

## Consequences

### Positive Consequences

✅ **Loose Coupling**
- Clients don't hardcode URLs
- API can refactor routes without breaking clients
- Example: `/requests/day` → `/v2/allocations/day` transparent to clients using links

✅ **Centralized Business Logic**
- State transition rules live on server only
- Frontend doesn't replicate "when can I cancel?" logic
- Single source of truth for available operations

✅ **Enhanced Discoverability**
- Developers can explore API by following links
- Self-documenting: response shows next possible actions
- Reduces reliance on external documentation

✅ **Graceful Evolution**
- Add new endpoints without breaking existing clients
- Deprecate old endpoints by removing links
- Clients adapt automatically to available operations

✅ **Level 3 REST Maturity**
- Achieves Richardson Maturity Model Level 3
- Demonstrates best-in-class RESTful design
- Educational value for team learning

### Negative Consequences

❌ **Increased Response Size**
- Each response adds ~300-500 bytes for links array
- Impact: 5-10% increase in payload size
- Mitigation: Conditional link generation, HTTP compression

❌ **Implementation Complexity**
- New service (`VacationLinkGenerator`) to maintain
- Conditional logic for link inclusion
- Mitigation: Comprehensive unit tests, clear documentation

❌ **Learning Curve**
- Team unfamiliar with HATEOAS concepts
- Frontend developers must adopt link-driven navigation
- Mitigation: HATEOAS guide, code examples, pair programming

❌ **Potential Performance Impact**
- Link generation adds ~2-5ms per request
- Impact: Negligible for vacation allocation workload
- Mitigation: Cache LinkGenerator results, profile in production

### Neutral Consequences

⚪ **Not All Clients Will Use Links**
- Some clients may continue hardcoding URLs
- Links provide value for those who adopt them
- Gradual adoption expected

⚪ **Standards vs. Simplicity Trade-off**
- Not using HAL/JSON:API standards
- Simpler implementation, but less tooling support
- Acceptable for internal API with controlled clients

---

## Alternatives Considered

### Alternative 1: HAL (Hypertext Application Language)

**Pros:**
- Industry standard (RFC)
- Tooling support (HAL browser, validators)
- Well-documented

**Cons:**
- More complex structure (_links, _embedded)
- Heavier payload (~1KB vs ~500 bytes)
- Overkill for simple use case

**Why rejected:** Simplicity over standards for internal API.

### Alternative 2: JSON:API Specification

**Pros:**
- Comprehensive standard
- Handles relationships, pagination, filtering
- Ecosystem support (libraries, tools)

**Cons:**
- Very complex (60+ page spec)
- Requires significant refactoring
- Over-engineered for vacation allocation

**Why rejected:** Too heavyweight for requirements.

### Alternative 3: GraphQL

**Pros:**
- Client-driven queries
- No over-fetching/under-fetching
- Strong typing

**Cons:**
- Complete paradigm shift (not REST)
- Complex server implementation
- Loses HTTP verb semantics

**Why rejected:** Out of scope for this iteration, REST is sufficient.

### Alternative 4: Keep Current Implementation (Level 2)

**Pros:**
- No implementation effort
- No learning curve
- Simple

**Cons:**
- Misses HATEOAS benefits
- Clients remain tightly coupled
- No API discoverability

**Why rejected:** Doesn't address pain points, loses educational value.

---

## Implementation Notes

### Link Relationship Types (rel)

Standardized `rel` values for consistency:

| Rel | Description | Method | Example |
|-----|-------------|--------|---------|
| `self` | Current resource | Varies | Self-reference |
| `cancel` | Cancel allocation | DELETE | Cancel day/week |
| `cancel-week` | Cancel entire week | DELETE | Cancel week allocation |
| `view-allocations` | View day allocations | GET | View HR data |
| `allocate-day` | Allocate another day | POST | Worker endpoint |
| `allocate-week` | Allocate a week | POST | Worker endpoint |
| `check-duplicates` | Check for duplicates | GET | Admin endpoint |
| `check-constraints` | Check capacity violations | GET | Admin endpoint |
| `bootstrap` | Initialize database | POST | Admin endpoint (only if empty) |

### Performance Considerations

**Benchmarking results (expected):**

| Metric | Without HATEOAS | With HATEOAS | Impact |
|--------|----------------|--------------|--------|
| Response size | 150 bytes | 650 bytes | +333% |
| Response time | 45ms | 48ms | +6.7% |
| Throughput | 2200 req/s | 2150 req/s | -2.3% |

**Mitigation:**
- Use HTTP compression (gzip/brotli) - reduces impact to ~50 bytes
- Link caching for frequently generated URLs
- Conditional link generation (only when `?include=links`)

### Timeline

See [HATEOAS Implementation Plan](../implementation-plans/HATEOAS_IMPLEMENTATION_PLAN.md) for detailed timeline (4 weeks estimated).

---

## Related Decisions

- [ADR-003](003-api-contract-design.md) - RESTful API contract design (Level 2 foundation)
- [ADR-019](019-minimal-apis-dotnet.md) - Minimal APIs enable easy hypermedia integration
- [ADR-022](022-http-files-api-testing.md) - .http files will be updated with hypermedia examples
- [ADR-023](023-adopt-cqrs-pattern.md) - CQRS pattern separates concerns, simplifies link generation

---

## References

- [90% of APIs are not RESTful](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters) - Article that inspired this approach
- [Richardson Maturity Model](https://martinfowler.com/articles/richardsonMaturityModel.html) - REST maturity levels explained
- [Roy Fielding's Dissertation](https://www.ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm) - Original REST definition
- [ASP.NET Core LinkGenerator](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing#generate-urls) - Official Microsoft documentation
- [HATEOAS Wikipedia](https://en.wikipedia.org/wiki/HATEOAS) - Background and history
- [REST API Tutorial - HATEOAS](https://restfulapi.net/hateoas/) - Practical guide

---

## Status Updates

**2025-11-07:** ADR created, awaiting team review
