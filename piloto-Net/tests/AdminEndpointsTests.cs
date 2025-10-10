using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using VacationApi.Models;

namespace Tests;

/// <summary>
/// Integration tests for Admin/HR endpoints
/// </summary>
public class AdminEndpointsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AdminEndpointsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetDayAllocations_WithValidParameters_ReturnsOk()
    {
        // Arrange
        var day = "2025-06-15";
        var deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        // Act
        var response = await _client.GetAsync($"/admin/day-allocations?day={day}&deptIdHex={deptIdHex}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("slots", result);
    }

    [Fact]
    public async Task GetDayAllocations_WithMissingParameters_ReturnsBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/admin/day-allocations?day=2025-06-15");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetCheckDuplicates_WithDeptIdHex_ReturnsOk()
    {
        // Arrange
        var deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        // Act
        var response = await _client.GetAsync($"/admin/check-duplicates?deptIdHex={deptIdHex}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("duplicatesFound", result);
        Assert.Contains("duplicates", result);
    }

    [Fact]
    public async Task GetCheckDuplicates_WithoutDeptIdHex_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/admin/check-duplicates");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("duplicatesFound", result);
    }

    [Fact]
    public async Task GetAuditTrail_WithLimit_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/admin/audit-trail?limit=10");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("count", result);
        Assert.Contains("events", result);
    }

    [Fact]
    public async Task GetAuditTrail_WithCorrelationId_ReturnsOk()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();

        // Act
        var response = await _client.GetAsync($"/admin/audit-trail?correlationId={correlationId}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("events", result);
    }

    [Fact]
    public async Task GetAuditTrail_WithDay_ReturnsOk()
    {
        // Arrange
        var day = "2025-06-15";

        // Act
        var response = await _client.GetAsync($"/admin/audit-trail?day={day}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("events", result);
    }

    [Fact]
    public async Task GetAuditTrail_WithEmployeeIdHex_ReturnsOk()
    {
        // Arrange
        var employeeIdHex = "cccccccccccccccccccccccccccccccc";

        // Act
        var response = await _client.GetAsync($"/admin/audit-trail?employeeIdHex={employeeIdHex}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("events", result);
    }

    [Fact]
    public async Task GetCheckConstraints_WithDeptIdHex_ReturnsOk()
    {
        // Arrange
        var deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

        // Act
        var response = await _client.GetAsync($"/admin/check-constraints?deptIdHex={deptIdHex}");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("violationsFound", result);
        Assert.Contains("violations", result);
    }

    [Fact]
    public async Task GetCheckConstraints_WithoutDeptIdHex_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/admin/check-constraints");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("violationsFound", result);
    }

    [Fact]
    public async Task GetSystemStats_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/admin/stats");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("slots", result);
        Assert.Contains("audit", result);
        Assert.Contains("total", result);
        Assert.Contains("allocated", result);
        Assert.Contains("available", result);
        Assert.Contains("utilizationPercent", result);
        Assert.Contains("totalEvents", result);
    }

    [Fact]
    public async Task PostBootstrap_ReturnsOk()
    {
        // Act
        var response = await _client.PostAsync("/admin/bootstrap", null);

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadAsStringAsync();
        Assert.NotNull(result);
        Assert.Contains("success", result);
    }
}
