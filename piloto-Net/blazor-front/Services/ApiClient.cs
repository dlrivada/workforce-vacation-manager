using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using blazor_front.Models;

namespace blazor_front.Services;

/// <summary>
/// API client with HATEOAS support
///
/// PHILOSOPHY:
/// - Use these methods ONLY for entry points (initial requests)
/// - For subsequent actions, use FollowLink() from this service
/// - This way we minimize hardcoded URLs and let the server drive navigation
///
/// See: https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters
/// </summary>
public class ApiClient
{
    private readonly HttpClient _http;
    private readonly JsonSerializerOptions _jsonOptions;

    public ApiClient(HttpClient http)
    {
        _http = http;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// POST request with optional HATEOAS support
    /// </summary>
    public async Task<HttpResponseMessage> PostAsync<T>(string path, T body, bool enableHateoas = false, Dictionary<string, string>? headers = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Content = new StringContent(JsonSerializer.Serialize(body, _jsonOptions), Encoding.UTF8, "application/json");

        if (enableHateoas)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/hal+json"));
        }

        if (headers != null)
        {
            foreach (var header in headers)
            {
                request.Headers.Add(header.Key, header.Value);
            }
        }

        return await _http.SendAsync(request);
    }

    /// <summary>
    /// GET request with optional HATEOAS support
    /// </summary>
    public async Task<HttpResponseMessage> GetAsync(string path, bool enableHateoas = false)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);

        if (enableHateoas)
        {
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/hal+json"));
        }

        return await _http.SendAsync(request);
    }

    /// <summary>
    /// Helper to follow a HATEOAS link
    ///
    /// CRITICAL: This method uses the href from the link, NOT a hardcoded URL!
    /// The server controls routing, the client just follows the provided links.
    /// </summary>
    public async Task<HttpResponseMessage> FollowLinkAsync(Link link, object? body = null)
    {
        var request = new HttpRequestMessage(new HttpMethod(link.Method), link.Href);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/hal+json"));

        if (body != null && (link.Method == "POST" || link.Method == "PUT" || link.Method == "PATCH"))
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, _jsonOptions), Encoding.UTF8, "application/json");
        }

        return await _http.SendAsync(request);
    }

    /// <summary>
    /// Deserialize response with HATEOAS support
    /// </summary>
    public async Task<T?> DeserializeAsync<T>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(content, _jsonOptions);
    }
}

/// <summary>
/// Entry point URLs - These are the ONLY hardcoded URLs in the app
/// Everything else should be discovered through HATEOAS links
///
/// Philosophy: Think of these as "bookmarks" - the server will provide
/// all subsequent navigation through hypermedia links.
/// </summary>
public static class ApiEntryPoints
{
    // Worker endpoints
    public const string AllocateDay = "/requests/day";
    public const string AllocateWeek = "/requests/week";

    // Admin/HR endpoints
    public static string DayAllocations(string day, string deptId) =>
        $"/admin/day-allocations?day={day}&deptIdHex={deptId}";

    public const string Stats = "/admin/stats";
    public const string CheckDuplicates = "/admin/check-duplicates";
    public const string CheckConstraints = "/admin/check-constraints";
    public const string AuditTrail = "/admin/audit-trail";
    public const string Bootstrap = "/admin/bootstrap";

    // System
    public const string Health = "/health";
}
