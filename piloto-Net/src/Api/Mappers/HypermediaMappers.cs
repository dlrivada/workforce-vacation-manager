using LanguageExt;
using static LanguageExt.Prelude;
using VacationApi.Models;
using VacationApi.Hypermedia;

namespace VacationApi.Mappers;

/// <summary>
/// Extension methods for converting standard DTOs to HATEOAS-enabled DTOs with hypermedia links.
/// Uses functional programming patterns from LanguageExt.
/// </summary>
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
            Optional(response.Slots).Map(slots => slots.ToSeq()),
            deptIdHex
        );

        return new WeekResponseWithLinks(
            Status: response.Status,
            StartDay: response.StartDay,
            Slots: Optional(response.Slots).Map(slots => slots.ToSeq()),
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
