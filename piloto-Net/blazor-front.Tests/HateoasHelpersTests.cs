using Xunit;
using blazor_front.Models;

namespace blazor_front.Tests;

/// <summary>
/// Tests for HATEOAS helper functions
/// Philosophy: These utilities enable HATEOAS pattern where server controls UI via links
/// </summary>
public class HateoasHelpersTests
{
    [Fact]
    public void FindLink_WhenLinkExists_ReturnsLink()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = "cancel", Href = "/day/123/cancel", Method = "DELETE" }
            }
        };

        // Act
        var link = HateoasHelpers.FindLink(resource, "cancel");

        // Assert
        Assert.NotNull(link);
        Assert.Equal("cancel", link.Rel);
        Assert.Equal("/day/123/cancel", link.Href);
        Assert.Equal("DELETE", link.Method);
    }

    [Fact]
    public void FindLink_WhenLinkDoesNotExist_ReturnsNull()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" }
            }
        };

        // Act
        var link = HateoasHelpers.FindLink(resource, "nonexistent");

        // Assert
        Assert.Null(link);
    }

    [Fact]
    public void FindLink_WhenNoLinks_ReturnsNull()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = null
        };

        // Act
        var link = HateoasHelpers.FindLink(resource, "cancel");

        // Assert
        Assert.Null(link);
    }

    [Fact]
    public void HasLink_WhenLinkExists_ReturnsTrue()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = "cancel", Href = "/day/123/cancel", Method = "DELETE" }
            }
        };

        // Act & Assert
        Assert.True(HateoasHelpers.HasLink(resource, "cancel"));
    }

    [Fact]
    public void HasLink_WhenLinkDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" }
            }
        };

        // Act & Assert
        Assert.False(HateoasHelpers.HasLink(resource, "cancel"));
    }

    [Fact]
    public void HasLink_WhenNoLinks_ReturnsFalse()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = null
        };

        // Act & Assert
        Assert.False(HateoasHelpers.HasLink(resource, "cancel"));
    }

    [Fact]
    public void GetLinksByMethod_ReturnsOnlyMatchingMethod()
    {
        // Arrange
        var resource = new SystemStatsResponseWithLinks
        {
            Slots = new SlotsStats { Total = 100 },
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/stats", Method = "GET" },
                new Link { Rel = "view", Href = "/stats/view", Method = "GET" },
                new Link { Rel = "update", Href = "/stats", Method = "PUT" },
                new Link { Rel = "delete", Href = "/stats", Method = "DELETE" }
            }
        };

        // Act
        var getLinks = HateoasHelpers.GetLinksByMethod(resource, "GET");

        // Assert
        Assert.Equal(2, getLinks.Count);
        Assert.All(getLinks, link => Assert.Equal("GET", link.Method));
    }

    [Fact]
    public void GetLinksByMethod_WhenNoMatches_ReturnsEmptyList()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" }
            }
        };

        // Act
        var deleteLinks = HateoasHelpers.GetLinksByMethod(resource, "DELETE");

        // Assert
        Assert.Empty(deleteLinks);
    }

    [Fact]
    public void HasActions_WhenActionLinksExist_ReturnsTrue()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = "cancel", Href = "/day/123/cancel", Method = "DELETE" }
            }
        };

        // Act & Assert
        Assert.True(HateoasHelpers.HasActions(resource));
    }

    [Fact]
    public void HasActions_WhenOnlySelfLink_ReturnsFalse()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" }
            }
        };

        // Act & Assert
        Assert.False(HateoasHelpers.HasActions(resource));
    }

    [Fact]
    public void HasActions_WhenNoLinks_ReturnsFalse()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = null
        };

        // Act & Assert
        Assert.False(HateoasHelpers.HasActions(resource));
    }

    [Fact]
    public void LinkRelationship_Constants_AreCorrect()
    {
        // Assert - Verify all link relationship constants
        Assert.Equal("self", LinkRelationship.Self);
        Assert.Equal("cancel", LinkRelationship.Cancel);
        Assert.Equal("cancel-week", LinkRelationship.CancelWeek);
        Assert.Equal("view-allocations", LinkRelationship.ViewAllocations);
        Assert.Equal("allocate-day", LinkRelationship.AllocateDay);
        Assert.Equal("allocate-week", LinkRelationship.AllocateWeek);
        Assert.Equal("check-duplicates", LinkRelationship.CheckDuplicates);
        Assert.Equal("check-constraints", LinkRelationship.CheckConstraints);
        Assert.Equal("bootstrap", LinkRelationship.Bootstrap);
        Assert.Equal("audit-trail", LinkRelationship.AuditTrail);
    }

    [Fact]
    public void HateoasPhilosophy_UIRenderedBasedOnServerProvidedLinks()
    {
        // This test demonstrates the HATEOAS philosophy:
        // Client renders actions ONLY if server provides the link
        // NO business logic like "if (status === 'HELD' && !isExpired(...))" in client!

        // Scenario: Server allows cancellation
        var resourceWithCancelAction = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/slot/123", Method = "GET" },
                new Link { Rel = "cancel", Href = "/slot/123/cancel", Method = "DELETE" }
            }
        };

        // Scenario: Server does NOT allow cancellation (e.g., day is FULL)
        var resourceWithoutCancelAction = new DayResponseWithLinks
        {
            Status = "FULL",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/slot/456", Method = "GET" }
            }
        };

        // Client should show cancel button ONLY if link exists
        // ✅ CORRECT: Check if server provided the link
        Assert.True(HateoasHelpers.HasLink(resourceWithCancelAction, "cancel"));
        Assert.False(HateoasHelpers.HasLink(resourceWithoutCancelAction, "cancel"));

        // ❌ WRONG (old way): Client checks business rules
        // if (status === "SUCCESS") { showCancel(); }  // DON'T DO THIS!
    }
}
