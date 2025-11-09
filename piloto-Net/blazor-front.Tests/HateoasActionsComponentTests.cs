using Xunit;
using Bunit;
using blazor_front.Models;
using blazor_front.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using RichardSzalay.MockHttp;

namespace blazor_front.Tests;

/// <summary>
/// Tests for HateoasActions Blazor component
/// Philosophy: Component renders actions ONLY based on server-provided links
/// </summary>
public class HateoasActionsComponentTests : TestContext
{
    public HateoasActionsComponentTests()
    {
        // Setup mock HttpClient
        var mockHttp = new MockHttpMessageHandler();
        var httpClient = mockHttp.ToHttpClient();
        httpClient.BaseAddress = new Uri("https://localhost:5000");

        Services.AddSingleton(httpClient);
        Services.AddScoped<ApiClient>();
    }

    [Fact]
    public void Component_WhenNoLinks_ShowsNoActionsMessage()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>()
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        cut.MarkupMatches("<div class=\"hateoas-actions\"><p class=\"text-muted fst-italic\">No actions available</p></div>");
    }

    [Fact]
    public void Component_WhenOnlySelfLink_ShowsNoActionsMessage()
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
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("No actions available", cut.Markup);
    }

    [Fact]
    public void Component_WhenCancelLinkProvided_RendersCancelButton()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.Cancel, Href = "/day/123/cancel", Method = "DELETE" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("Cancel Day", cut.Markup);
    }

    [Fact]
    public void Component_WhenCancelLinkNotProvided_DoesNotRenderCancelButton()
    {
        // Arrange - Server doesn't provide cancel link (e.g., day is FULL)
        var resource = new DayResponseWithLinks
        {
            Status = "FULL",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert - Cancel button should NOT appear
        Assert.DoesNotContain("Cancel Day", cut.Markup);
    }

    [Fact]
    public void Component_WhenCancelWeekLinkProvided_RendersCancelWeekButton()
    {
        // Arrange
        var resource = new WeekResponseWithLinks
        {
            Status = "SUCCESS",
            StartDay = "2026-12-21",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/week/123", Method = "GET" },
                new Link { Rel = LinkRelationship.CancelWeek, Href = "/week/123/cancel", Method = "DELETE" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("Cancel Week", cut.Markup);
    }

    [Fact]
    public void Component_WhenViewAllocationsLinkProvided_RendersViewAllocationsButton()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.ViewAllocations, Href = "/admin/day-allocations?day=2026-12-25", Method = "GET" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("View Allocations", cut.Markup);
    }

    [Fact]
    public void Component_WhenAllocateDayLinkProvided_RendersAllocateAnotherDayButton()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.AllocateDay, Href = "/requests/day", Method = "POST" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("Allocate Another Day", cut.Markup);
    }

    [Fact]
    public void Component_WhenAllocateWeekLinkProvided_RendersAllocateWeekButton()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.AllocateWeek, Href = "/requests/week", Method = "POST" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("Allocate Week", cut.Markup);
    }

    [Fact]
    public void Component_WhenMultipleLinksProvided_RendersMultipleButtons()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.Cancel, Href = "/day/123/cancel", Method = "DELETE" },
                new Link { Rel = LinkRelationship.ViewAllocations, Href = "/admin/day-allocations?day=2026-12-25", Method = "GET" },
                new Link { Rel = LinkRelationship.AllocateDay, Href = "/requests/day", Method = "POST" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert
        Assert.Contains("Cancel Day", cut.Markup);
        Assert.Contains("View Allocations", cut.Markup);
        Assert.Contains("Allocate Another Day", cut.Markup);
    }

    [Fact]
    public void Component_WhenGenericActionLinkProvided_RendersFormattedButton()
    {
        // Arrange
        var resource = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/resource/123", Method = "GET" },
                new Link { Rel = "custom-action", Href = "/resource/123/custom", Method = "POST" }
            }
        };

        // Act
        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, resource));

        // Assert - Should format "custom-action" -> "Custom Action"
        Assert.Contains("Custom Action", cut.Markup);
    }

    [Fact]
    public void HateoasPhilosophy_UIDrivenByServerState()
    {
        // This test demonstrates HATEOAS philosophy:
        // UI adapts to server state WITHOUT client-side business logic

        // Scenario 1: User allocated a day successfully - server provides cancel link
        var successResponse = new DayResponseWithLinks
        {
            Status = "SUCCESS",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                new Link { Rel = LinkRelationship.Cancel, Href = "/day/123/cancel", Method = "DELETE" },
                new Link { Rel = LinkRelationship.AllocateDay, Href = "/requests/day", Method = "POST" }
            }
        };

        var cut = RenderComponent<Components.HateoasActions>(parameters => parameters
            .Add(p => p.Resource, successResponse));

        // Client shows Cancel button because server provided the link
        Assert.Contains("Cancel Day", cut.Markup);

        // Scenario 2: Day is now FULL - server stops providing cancel link
        var fullDayResponse = new DayResponseWithLinks
        {
            Status = "FULL",
            Day = "2026-12-25",
            Links = new List<Link>
            {
                new Link { Rel = "self", Href = "/day/123", Method = "GET" },
                // NO cancel link - server controls this based on state
                new Link { Rel = LinkRelationship.AllocateDay, Href = "/requests/day", Method = "POST" }
            }
        };

        cut.SetParametersAndRender(parameters => parameters
            .Add(p => p.Resource, fullDayResponse));

        // Cancel button disappears - UI adapts to server state
        // WITHOUT any client-side business logic checking status, expiry, etc.
        Assert.DoesNotContain("Cancel Day", cut.Markup);
    }
}
