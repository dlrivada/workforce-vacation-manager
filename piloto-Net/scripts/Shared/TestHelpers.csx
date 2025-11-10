#!/usr/bin/env dotnet-script
// TestHelpers.csx
// C# shared testing utilities for vacation API validation
// Equivalent to PowerShell TestHelpers.psm1

#r "nuget: Newtonsoft.Json, 13.0.3"

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

// Test result and runner classes
public class TestResult
{
    public string Name { get; set; }
    public bool Passed { get; set; }
    public string Detail { get; set; }
}

public class TestRunner
{
    private List<TestResult> Results { get; } = new();
    public int PassedCount { get; private set; }
    public int TotalCount { get; private set; }

    public void AddResult(string name, bool passed, string detail = "")
    {
        var result = new TestResult
        {
            Name = name,
            Passed = passed,
            Detail = detail
        };

        Results.Add(result);
        TotalCount++;

        if (passed)
        {
            PassedCount++;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[PASS] {name}");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[FAIL] {name}");
        }

        if (!string.IsNullOrEmpty(detail))
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"      {detail}");
        }

        Console.ResetColor();
    }

    public void PrintSummary()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("============ RESUMEN ============");
        Console.ResetColor();

        foreach (var result in Results)
        {
            var statusText = result.Passed ? "OK" : "FAIL";
            var color = result.Passed ? ConsoleColor.Green : ConsoleColor.Red;
            var testName = result.Name.Trim();

            Console.ForegroundColor = color;
            Console.WriteLine($"{testName,-65} {statusText}");

            if (!string.IsNullOrEmpty(result.Detail))
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"{result.Detail,67}");
            }

            Console.ResetColor();
        }

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"----------------------------------\nPassed {PassedCount}/{TotalCount}");
        Console.ResetColor();

        if (PassedCount == TotalCount)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ All tests passed");
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ Some tests failed - check API logs");
        }

        Console.ResetColor();
    }

    public int GetExitCode() => PassedCount == TotalCount ? 0 : 1;
}

// API response wrapper
public class ApiResponse
{
    public int StatusCode { get; set; }
    public string BodyRaw { get; set; }
    public dynamic Body { get; set; }
    public long ResponseTime { get; set; }  // Time in milliseconds
}

// Global HttpClient with SSL certificate bypass for self-signed certs
public static class HttpClientFactory
{
    private static HttpClient _client;

    public static HttpClient Create()
    {
        if (_client != null) return _client;

        var handler = new HttpClientHandler();
        handler.ServerCertificateCustomValidationCallback =
            (message, cert, chain, sslPolicyErrors) => true; // Accept self-signed certs

        _client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        return _client;
    }
}

// Utility functions
public static string NewEmployeeHex()
{
    return Guid.NewGuid().ToString("N");
}

public static async Task<ApiResponse> ApiPost(string url, object body, Dictionary<string, string> headers = null)
{
    var client = HttpClientFactory.Create();
    var json = JsonConvert.SerializeObject(body);
    var content = new StringContent(json, Encoding.UTF8, "application/json");

    // Add custom headers if provided
    if (headers != null)
    {
        foreach (var header in headers)
        {
            content.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
    }

    var sw = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        var response = await client.PostAsync(url, content);
        var responseBody = await response.Content.ReadAsStringAsync();
        sw.Stop();

        dynamic bodyObj = null;
        try
        {
            bodyObj = JsonConvert.DeserializeObject<dynamic>(responseBody);
        }
        catch
        {
            // Body is not JSON, leave as null
        }

        return new ApiResponse
        {
            StatusCode = (int)response.StatusCode,
            BodyRaw = responseBody,
            Body = bodyObj,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
    catch (HttpRequestException ex)
    {
        sw.Stop();
        return new ApiResponse
        {
            StatusCode = 0,
            BodyRaw = ex.Message,
            Body = null,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
    catch (TaskCanceledException)
    {
        sw.Stop();
        return new ApiResponse
        {
            StatusCode = 0,
            BodyRaw = "Request timeout",
            Body = null,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
}

public static async Task<ApiResponse> ApiGet(string url, Dictionary<string, string> headers = null)
{
    var client = HttpClientFactory.Create();
    var request = new HttpRequestMessage(HttpMethod.Get, url);

    // Add custom headers if provided
    if (headers != null)
    {
        foreach (var header in headers)
        {
            request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
    }

    var sw = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        var response = await client.SendAsync(request);
        var responseBody = await response.Content.ReadAsStringAsync();
        sw.Stop();

        dynamic bodyObj = null;
        try
        {
            bodyObj = JsonConvert.DeserializeObject<dynamic>(responseBody);
        }
        catch
        {
            // Body is not JSON, leave as null
        }

        return new ApiResponse
        {
            StatusCode = (int)response.StatusCode,
            BodyRaw = responseBody,
            Body = bodyObj,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
    catch (HttpRequestException ex)
    {
        sw.Stop();
        return new ApiResponse
        {
            StatusCode = 0,
            BodyRaw = ex.Message,
            Body = null,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
    catch (TaskCanceledException)
    {
        sw.Stop();
        return new ApiResponse
        {
            StatusCode = 0,
            BodyRaw = "Request timeout",
            Body = null,
            ResponseTime = sw.ElapsedMilliseconds
        };
    }
}

public static async Task<bool> TestApiHealth(string baseUrl)
{
    try
    {
        var response = await ApiGet($"{baseUrl}/health");
        if (response.StatusCode == 200 && response.Body != null)
        {
            return response.Body.ok == true;
        }
        return false;
    }
    catch
    {
        return false;
    }
}
