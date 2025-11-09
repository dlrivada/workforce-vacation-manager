using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using VacationApi.Models;
using VacationApi.Hypermedia;

namespace Tests;

/// <summary>
/// EN: Integration tests for HATEOAS functionality with content negotiation.
/// EN: Tests verify that endpoints return hypermedia links when Accept headers request them.
/// ES: Tests de integración para funcionalidad HATEOAS con negociación de contenido.
/// ES: Tests verifican que endpoints devuelven enlaces hypermedia cuando los headers Accept lo solicitan.
/// </summary>
[Collection("Database collection")]
public class HateoasIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public HateoasIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    #region Day Allocation HATEOAS Tests

    [Fact]
    public async Task PostDayRequest_WithHalJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-25"
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/day")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Verify response has Links array
            Assert.True(root.TryGetProperty("links", out var linksElement), "HATEOAS response should include links property");
            Assert.Equal(JsonValueKind.Array, linksElement.ValueKind);
            Assert.True(linksElement.GetArrayLength() > 0, "HATEOAS response should include at least one link");

            // Verify at least one link has rel="self"
            bool hasSelfLink = false;
            foreach (var link in linksElement.EnumerateArray())
            {
                if (link.TryGetProperty("rel", out var rel) && rel.GetString() == "self")
                {
                    hasSelfLink = true;
                    break;
                }
            }
            Assert.True(hasSelfLink, "HATEOAS response should include a self link");
        }
    }

    [Fact]
    public async Task PostDayRequest_WithVndApiJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-26"
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/day")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/vnd.api+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("links", out var linksElement));
            Assert.True(linksElement.GetArrayLength() > 0);
        }
    }

    [Fact]
    public async Task PostDayRequest_WithoutHateoasAccept_ReturnsStandardResponse()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-27"
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/day")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Standard response should have status but NOT links
            Assert.True(root.TryGetProperty("status", out var status));
            Assert.Equal("SUCCESS", status.GetString());
            Assert.False(root.TryGetProperty("links", out _), "Standard JSON response should not include links");
        }
    }

    #endregion

    #region Week Allocation HATEOAS Tests

    [Fact]
    public async Task PostWeekRequest_WithHalJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            startDay = "2025-05-05" // Monday
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/week")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("links", out var linksElement));
            Assert.True(linksElement.GetArrayLength() > 0);

            bool hasSelfLink = false;
            foreach (var link in linksElement.EnumerateArray())
            {
                if (link.TryGetProperty("rel", out var rel) && rel.GetString() == "self")
                {
                    hasSelfLink = true;
                    break;
                }
            }
            Assert.True(hasSelfLink);
        }
    }

    [Fact]
    public async Task PostWeekRequest_WithVndApiJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            startDay = "2025-05-12" // Monday
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/week")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/vnd.api+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("links", out var linksElement));
            Assert.True(linksElement.GetArrayLength() > 0);
        }
    }

    #endregion

    #region Admin/HR Endpoints HATEOAS Tests

    [Fact]
    public async Task GetDayAllocations_WithHalJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var day = "2025-12-25";
        var deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        var httpRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/admin/day-allocations?day={day}&deptIdHex={deptIdHex}");
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("links", out var linksElement));
        Assert.True(linksElement.GetArrayLength() > 0);

        bool hasSelfLink = false;
        foreach (var link in linksElement.EnumerateArray())
        {
            if (link.TryGetProperty("rel", out var rel) && rel.GetString() == "self")
            {
                hasSelfLink = true;
                break;
            }
        }
        Assert.True(hasSelfLink);
    }

    [Fact]
    public async Task GetSystemStats_WithHalJsonAccept_ReturnsHateoasLinks()
    {
        // Arrange
        var httpRequest = new HttpRequestMessage(HttpMethod.Get, "/admin/stats");
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("links", out var linksElement));
        Assert.True(linksElement.GetArrayLength() > 0);

        bool hasSelfLink = false;
        foreach (var link in linksElement.EnumerateArray())
        {
            if (link.TryGetProperty("rel", out var rel) && rel.GetString() == "self")
            {
                hasSelfLink = true;
                break;
            }
        }
        Assert.True(hasSelfLink);
    }

    #endregion

    #region Link Validation Tests

    [Fact]
    public async Task DayAllocationLinks_ContainValidHttpMethods()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-28"
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/day")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("links", out var linksElement));

            // Verify all links have valid HTTP methods
            foreach (var link in linksElement.EnumerateArray())
            {
                Assert.True(link.TryGetProperty("method", out var method));
                var methodStr = method.GetString();
                Assert.NotNull(methodStr);
                Assert.Contains(methodStr, new[] { "GET", "POST", "PUT", "DELETE", "PATCH" });
            }
        }
    }

    [Fact]
    public async Task DayAllocationLinks_HaveAbsoluteUrls()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-29"
        };

        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/requests/day")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("Accept", "application/hal+json");

        // Act
        var response = await _client.SendAsync(httpRequest);

        // Assert
        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("links", out var linksElement));

            // Verify all links have absolute URLs
            foreach (var link in linksElement.EnumerateArray())
            {
                Assert.True(link.TryGetProperty("href", out var href));
                var hrefStr = href.GetString();
                Assert.NotNull(hrefStr);
                Assert.True(Uri.IsWellFormedUriString(hrefStr, UriKind.Absolute),
                    $"Link href '{hrefStr}' should be an absolute URL");
            }
        }
    }

    #endregion

    #region Content Negotiation Backward Compatibility

    [Fact]
    public async Task AllEndpoints_WithoutAcceptHeader_StillWork()
    {
        // Verify backward compatibility: endpoints work without Accept header (default to JSON)

        // Day allocation
        var dayRequest = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-12-30"
        };
        var dayResponse = await _client.PostAsJsonAsync("/requests/day", dayRequest);
        Assert.True(dayResponse.IsSuccessStatusCode || dayResponse.StatusCode == HttpStatusCode.Conflict);

        // Week allocation
        var weekRequest = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            startDay = "2025-05-19" // Monday
        };
        var weekResponse = await _client.PostAsJsonAsync("/requests/week", weekRequest);
        Assert.True(weekResponse.IsSuccessStatusCode || weekResponse.StatusCode == HttpStatusCode.Conflict);

        // Day allocations query
        var allocResponse = await _client.GetAsync("/admin/day-allocations?day=2025-12-30&deptIdHex=bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb");
        allocResponse.EnsureSuccessStatusCode();

        // Stats
        var statsResponse = await _client.GetAsync("/admin/stats");
        statsResponse.EnsureSuccessStatusCode();
    }

    #endregion
}
