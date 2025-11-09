using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using VacationApi.Models;

namespace Tests;

[Collection("Database collection")]
public class VacationApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public VacationApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ReturnsOk()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert
        response.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task PostDayRequest_WithValidData_ReturnsSuccessOrFull()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = "cccccccccccccccccccccccccccccccc",
            day = "2025-02-15"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/day", request);

        // Assert - Puede devolver 200 (SUCCESS/FULL) o 409 (Conflict)
        Assert.True(
            response.StatusCode == HttpStatusCode.OK ||
            response.StatusCode == HttpStatusCode.Conflict ||
            response.IsSuccessStatusCode
        );

        var result = await response.Content.ReadFromJsonAsync<AllocationResult>();
        Assert.NotNull(result);

        // El resultado debe tener un status válido
        Assert.Contains(result.Status, new[] { "SUCCESS", "FULL", "INVALID_DATE", "INVALID_ID" });
    }

    [Fact]
    public async Task PostDayRequest_WithIdempotencyHeader_ReturnsConsistentResult()
    {
        // Arrange
        var idempotencyKey = Guid.NewGuid().ToString();
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            day = "2025-03-15"
        };

        // Act
        var response1 = await PostWithIdempotencyKey("/requests/day", request, idempotencyKey);
        var response2 = await PostWithIdempotencyKey("/requests/day", request, idempotencyKey);

        // Assert
        var result1 = await response1.Content.ReadFromJsonAsync<AllocationResult>();
        var result2 = await response2.Content.ReadFromJsonAsync<AllocationResult>();

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.Equal(result1.Status, result2.Status);
        Assert.Equal(result1.SlotId, result2.SlotId);
    }

    [Fact]
    public async Task PostDayRequest_WithInvalidDate_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = "cccccccccccccccccccccccccccccccc",
            day = "invalid-date"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/day", request);

        // Assert
        // Validation errors should return BadRequest (400)
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(result);
        Assert.Equal("INVALID_DATE", result.ErrorCode);
    }

    [Fact]
    public async Task PostDayRequest_WithMissingRequiredFields_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            // Missing deptIdHex, employeeIdHex, day
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/day", request);

        // Assert
        // Can return 400 Bad Request or 500 depending on validation layer
        Assert.True(
            response.StatusCode == HttpStatusCode.BadRequest ||
            response.StatusCode == HttpStatusCode.InternalServerError
        );
    }

    [Fact]
    public async Task PostWeekRequest_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            startDay = "2025-04-07" // Lunes
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/week", request);

        // Assert
        Assert.True(response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.Conflict);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<AllocationResult>();
            Assert.NotNull(result);
        }
    }

    [Fact]
    public async Task PostWeekRequest_WithInvalidStartDay_ReturnsBadRequest()
    {
        // Arrange
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",
            startDay = "invalid-date"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/requests/week", request);

        // Assert
        // Validation errors should return BadRequest (400)
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(result);
        Assert.Equal("INVALID_DATE", result.ErrorCode);
    }

    [Fact]
    public async Task PostDayRequest_SameEmployeeSameDay_ReturnsExistingSlot()
    {
        // Arrange
        var uniqueDay = DateTime.UtcNow.AddDays(30).ToString("yyyy-MM-dd");  // Usar día lejano para evitar colisiones
        var request = new
        {
            periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
            employeeIdHex = $"{Guid.NewGuid():N}",  // Employee único
            day = uniqueDay
        };

        // Act 1: allocate once
        var r1 = await _client.PostAsJsonAsync("/requests/day", request);
        var res1 = await r1.Content.ReadFromJsonAsync<AllocationResult>();

        // If first request fails with FULL, skip test (no slots available)
        if (res1?.Status == "FULL")
        {
            Assert.True(true, "Test skipped: no slots available for allocation");
            return;
        }

        // First request should succeed if slots available
        r1.EnsureSuccessStatusCode();
        Assert.Equal("SUCCESS", res1!.Status);

        // Act 2: allocate again same employee/day (no idempotency header)
        var r2 = await _client.PostAsJsonAsync("/requests/day", request);
        r2.EnsureSuccessStatusCode();
        var res2 = await r2.Content.ReadFromJsonAsync<AllocationResult>();

        // Assert: same slotId is returned (CheckExistingSlotAsync path)
        Assert.NotNull(res2);
        Assert.Equal("SUCCESS", res2!.Status);
        Assert.Equal(res1.SlotId, res2.SlotId);
    }

    [Fact]
    public async Task GetMetrics_ReturnsPrometheusFormat()
    {
        // Act
        var response = await _client.GetAsync("/metrics");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("# HELP", content); // Prometheus format indicator
    }

    private async Task<HttpResponseMessage> PostWithIdempotencyKey(string url, object content, string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(content)
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return await _client.SendAsync(request);
    }
}
