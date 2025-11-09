using System.Text.Json.Serialization;

namespace blazor_front.Models;

/// <summary>
/// HATEOAS Link representation
///
/// Philosophy: The client NEVER hardcodes URLs or business logic.
/// The server provides links dynamically based on resource state.
///
/// See: https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters
/// </summary>
public class Link
{
    [JsonPropertyName("rel")]
    public string Rel { get; set; } = string.Empty;

    [JsonPropertyName("href")]
    public string Href { get; set; } = string.Empty;

    [JsonPropertyName("method")]
    public string Method { get; set; } = string.Empty;
}

/// <summary>
/// Base interface for HATEOAS-enabled resources
/// All hypermedia responses include a links array
/// </summary>
public interface IHypermediaResource
{
    [JsonPropertyName("links")]
    List<Link>? Links { get; set; }
}

/// <summary>
/// Day allocation response with HATEOAS links
/// </summary>
public class DayResponseWithLinks : IHypermediaResource
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("day")]
    public string Day { get; set; } = string.Empty;

    [JsonPropertyName("slotId")]
    public int? SlotId { get; set; }

    [JsonPropertyName("links")]
    public List<Link>? Links { get; set; }
}

/// <summary>
/// Week allocation response with HATEOAS links
/// </summary>
public class WeekResponseWithLinks : IHypermediaResource
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("startDay")]
    public string StartDay { get; set; } = string.Empty;

    [JsonPropertyName("slots")]
    public List<WeekSlot>? Slots { get; set; }

    [JsonPropertyName("links")]
    public List<Link>? Links { get; set; }
}

public class WeekSlot
{
    [JsonPropertyName("day")]
    public string Day { get; set; } = string.Empty;

    [JsonPropertyName("slotId")]
    public int SlotId { get; set; }
}

/// <summary>
/// System stats response with HATEOAS links
/// </summary>
public class SystemStatsResponseWithLinks : IHypermediaResource
{
    [JsonPropertyName("slots")]
    public SlotsStats Slots { get; set; } = new();

    [JsonPropertyName("audit")]
    public AuditStats Audit { get; set; } = new();

    [JsonPropertyName("links")]
    public List<Link>? Links { get; set; }
}

public class SlotsStats
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("allocated")]
    public int Allocated { get; set; }

    [JsonPropertyName("available")]
    public int Available { get; set; }

    [JsonPropertyName("utilizationPercent")]
    public double UtilizationPercent { get; set; }
}

public class AuditStats
{
    [JsonPropertyName("totalEvents")]
    public int TotalEvents { get; set; }
}

/// <summary>
/// Link relationship constants matching backend
/// These are for TYPE CHECKING only - never use these to construct URLs!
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

/// <summary>
/// Helper methods for HATEOAS navigation
/// </summary>
public static class HateoasHelpers
{
    /// <summary>
    /// Find a link by relationship
    ///
    /// PHILOSOPHY: Instead of checking business rules (if status === 'HELD' && !isExpired...)
    /// we simply check if the server provided the link. If the link exists, the action is allowed.
    /// </summary>
    public static Link? FindLink(IHypermediaResource resource, string rel)
    {
        return resource.Links?.FirstOrDefault(link => link.Rel == rel);
    }

    /// <summary>
    /// Check if a resource has a specific link
    ///
    /// Usage in UI:
    /// @if (HateoasHelpers.HasLink(response, LinkRelationship.Cancel))
    /// {
    ///     <button @onclick="() => CancelAction()">Cancel</button>
    /// }
    ///
    /// This way the UI is driven by server state, not client-side business logic!
    /// </summary>
    public static bool HasLink(IHypermediaResource resource, string rel)
    {
        return FindLink(resource, rel) != null;
    }

    /// <summary>
    /// Extract all links of a specific HTTP method
    /// Useful for rendering action buttons
    /// </summary>
    public static List<Link> GetLinksByMethod(IHypermediaResource resource, string method)
    {
        return resource.Links?.Where(link => link.Method.Equals(method, StringComparison.OrdinalIgnoreCase)).ToList()
            ?? new List<Link>();
    }

    /// <summary>
    /// Check if any action links are available (excludes 'self')
    /// Useful to determine if a resource has any operations available
    /// </summary>
    public static bool HasActions(IHypermediaResource resource)
    {
        return resource.Links?.Any(link => link.Rel != LinkRelationship.Self) ?? false;
    }
}
