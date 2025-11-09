using LanguageExt;
using static LanguageExt.Prelude;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http.Extensions;
using VacationApi.Models;

namespace VacationApi.Hypermedia;

/// <summary>
/// Generates hypermedia links for vacation allocation resources
/// EN: Functional approach using Either&lt;Error, T&gt; and Option&lt;Link&gt;
/// ES: Enfoque funcional usando Either&lt;Error, T&gt; y Option&lt;Link&gt;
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
    /// Returns Seq&lt;Link&gt; (immutable sequence)
    /// </summary>
    public Seq<Link> GenerateDayAllocationLinks(
        string status,
        string day,
        Option<long> slotId,
        string deptIdHex)
    {
        var httpContext = _httpContextAccessor.HttpContext!;

        // Build links functionally using sequence operations
        var links = Seq<Link>();

        // Self link (always present)
        links = links.Add(
            Link.CreateUnsafe(
                href: httpContext.Request.GetEncodedUrl(),
                rel: LinkRelationship.Self,
                method: "POST"
            )
        );

        // Conditional links based on state
        return links
            .Append(GenerateViewAllocationsLink(httpContext, day, deptIdHex).ToSeq())
            .Append(GenerateCancelLinkIfSuccess(httpContext, status, slotId).ToSeq())
            .Append(GenerateAllocateDayLink(httpContext).ToSeq())
            .Append(GenerateAllocateWeekLink(httpContext).ToSeq());
    }

    /// <summary>
    /// Generate links for week allocation response
    /// Uses functional composition with Option&lt;Link&gt;
    /// </summary>
    public Seq<Link> GenerateWeekAllocationLinks(
        string status,
        string startDay,
        Option<Seq<DaySlotInfo>> slots,
        string deptIdHex)
    {
        var ctx = _httpContextAccessor.HttpContext!;

        var selfLink = CreateSelfLink(ctx, "POST");
        var cancelLink = GenerateCancelWeekLinkIfSuccess(ctx, status, startDay);
        var viewLinks = slots.Match(
            Some: slotSeq => GenerateViewLinksForDays(ctx, slotSeq, deptIdHex),
            None: () => Seq<Option<Link>>()
        );

        return Seq1(selfLink)
            .Append(cancelLink.ToSeq())
            .Append(viewLinks.Somes());
    }

    /// <summary>
    /// Generate links for day allocations query response
    /// Simple version without Either (for cases where failures are unlikely)
    /// </summary>
    public Seq<Link> GenerateDayAllocationsQueryLinks(
        string day,
        string deptIdHex,
        int count,
        int maxSlots)
    {
        var ctx = _httpContextAccessor.HttpContext!;

        var links = Seq1(CreateSelfLink(ctx, "GET"));

        // Conditional allocate link (only if slots available)
        if (count < maxSlots)
        {
            links = links.Append(GenerateAllocateDayLink(ctx).ToSeq());
        }

        // Admin links
        return links.Append(GenerateCheckDuplicatesLink(ctx, deptIdHex).ToSeq());
    }

    /// <summary>
    /// Generate links for system stats response
    /// Shows conditional link based on state (bootstrap only if empty)
    /// </summary>
    public Seq<Link> GenerateSystemStatsLinks(SlotStatsResponse slotStats)
    {
        var ctx = _httpContextAccessor.HttpContext!;

        return Seq1(CreateSelfLink(ctx, "GET"))
            .Append(slotStats.Total == 0
                ? GenerateBootstrapLink(ctx).ToSeq()
                : Seq<Link>())
            .Append(GenerateCheckConstraintsLink(ctx).ToSeq())
            .Append(GenerateCheckDuplicatesLink(ctx, null).ToSeq());
    }

    // ========== Private Helper Methods (Pure Functions) ==========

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
    /// Generate view allocations link (returns Option&lt;Link&gt;)
    /// </summary>
    private Option<Link> GenerateViewAllocationsLink(
        HttpContext ctx,
        string day,
        string deptIdHex) =>
            from url in Optional(_linkGenerator.GetUriByAction(
                ctx,
                action: "GetDayAllocations",
                controller: null,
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
                      action: "CancelDayAllocation",
                      controller: null,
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
                      action: "CancelWeekAllocation",
                      controller: null,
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
            action: "AllocateDay",
            controller: null
        ))
        select Link.CreateUnsafe(url, LinkRelationship.AllocateDay, "POST");

    /// <summary>
    /// Generate allocate week link
    /// </summary>
    private Option<Link> GenerateAllocateWeekLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: "AllocateWeek",
            controller: null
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
                    action: "GetDayAllocations",
                    controller: null,
                    values: new { day = slot.Day, deptIdHex }
                ))
                select Link.CreateUnsafe(url, $"view-day-{slot.Day}", "GET")
            );

    /// <summary>
    /// Generate check duplicates link (Option version)
    /// </summary>
    private Option<Link> GenerateCheckDuplicatesLink(
        HttpContext ctx,
        string? deptIdHex) =>
            from url in Optional(_linkGenerator.GetUriByAction(
                ctx,
                action: "CheckDuplicates",
                controller: null,
                values: deptIdHex != null ? new { deptIdHex } : null
            ))
            select Link.CreateUnsafe(url, LinkRelationship.CheckDuplicates, "GET");

    /// <summary>
    /// Generate check constraints link
    /// </summary>
    private Option<Link> GenerateCheckConstraintsLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: "CheckConstraints",
            controller: null
        ))
        select Link.CreateUnsafe(url, LinkRelationship.CheckConstraints, "GET");

    /// <summary>
    /// Generate bootstrap link (only available when DB is empty)
    /// </summary>
    private Option<Link> GenerateBootstrapLink(HttpContext ctx) =>
        from url in Optional(_linkGenerator.GetUriByAction(
            ctx,
            action: "Bootstrap",
            controller: null
        ))
        select Link.CreateUnsafe(url, LinkRelationship.Bootstrap, "POST");
}
