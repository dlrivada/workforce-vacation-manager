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
