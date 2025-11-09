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

### 1.3 Fluent Link Builder (Optional - Advanced Functional Pattern)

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

/// <summary>
/// Usage example in VacationLinkGenerator (refactored version)
/// </summary>
public class VacationLinkGeneratorFluent
{
    private readonly LinkGenerator _linkGenerator;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VacationLinkGeneratorFluent(
        LinkGenerator linkGenerator,
        IHttpContextAccessor httpContextAccessor)
    {
        _linkGenerator = linkGenerator;
        _httpContextAccessor = httpContextAccessor;
    }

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

    // Helper methods remain the same...
    private Option<Link> GenerateViewAllocationsLink(HttpContext ctx, string day, string deptIdHex) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(AdminHREndpoints.GetDayAllocations),
            values: new { day, deptIdHex }
        ))
        select Link.CreateUnsafe(url, LinkRelationship.ViewAllocations, "GET");

    private Link GenerateCancelLink(HttpContext ctx, long slotId) =>
        Link.CreateUnsafe(
            _linkGenerator.GetUriByAction(
                ctx,
                action: nameof(VacationEndpoints.CancelDayAllocation),
                values: new { slotId }
            )!,
            LinkRelationship.Cancel,
            "DELETE"
        );

    private Option<Link> GenerateAllocateDayLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(VacationEndpoints.AllocateDay)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.AllocateDay, "POST");

    private Option<Link> GenerateAllocateWeekLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: nameof(VacationEndpoints.AllocateWeek)
        ))
        select Link.CreateUnsafe(url, LinkRelationship.AllocateWeekrel, "POST");
}
```

---

### 1.4 Register Service in DI Container

**File:** `src/Api/Configuration/ServiceConfiguration.cs`

```csharp
// HATEOAS support
services.AddHttpContextAccessor(); // Required for LinkGenerator
services.AddSingleton<VacationLinkGenerator>();

// Optional: Register fluent version if using LinkBuilder pattern
// services.AddSingleton<VacationLinkGeneratorFluent>();
```

**Decision**: Choose either the standard `VacationLinkGenerator` (simpler, Option-based) or `VacationLinkGeneratorFluent` (more composable). Both are functional, but the fluent version offers better composability at the cost of more complexity.

---
