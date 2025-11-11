namespace PilotoZeroScripts.Shared;

using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;

public static class ScriptGlobals
{
    public static string NewEmployeeHex() => Guid.NewGuid().ToString("N");

    public static string NewEmployeeObjectId() => NewEmployeeHex()[..24];

    public static async Task<ApiResponse> ApiPost(string url, object body, IDictionary<string, string>? headers = null)
    {
        var client = HttpClientFactory.Create();
        var json = SerializeBody(body);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        if (headers != null)
        {
            foreach (var header in headers)
            {
                content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await client.PostAsync(url, content).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            stopwatch.Stop();

            return new ApiResponse
            {
                StatusCode = (int)response.StatusCode,
                BodyRaw = responseBody,
                Body = TryParseDynamicJson(responseBody),
                ResponseTime = stopwatch.ElapsedMilliseconds
            };
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            return ApiResponse.FromException(ex.Message, stopwatch.ElapsedMilliseconds);
        }
        catch (TaskCanceledException)
        {
            stopwatch.Stop();
            return ApiResponse.FromException("Request timeout", stopwatch.ElapsedMilliseconds);
        }
    }

    public static async Task<ApiResponse> ApiGet(string url, IDictionary<string, string>? headers = null)
    {
        var client = HttpClientFactory.Create();
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (headers != null)
        {
            foreach (var header in headers)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await client.SendAsync(request).ConfigureAwait(false);
            var responseBody = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            stopwatch.Stop();

            return new ApiResponse
            {
                StatusCode = (int)response.StatusCode,
                BodyRaw = responseBody,
                Body = TryParseDynamicJson(responseBody),
                ResponseTime = stopwatch.ElapsedMilliseconds
            };
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            return ApiResponse.FromException(ex.Message, stopwatch.ElapsedMilliseconds);
        }
        catch (TaskCanceledException)
        {
            stopwatch.Stop();
            return ApiResponse.FromException("Request timeout", stopwatch.ElapsedMilliseconds);
        }
    }

    public static async Task<bool> TestApiHealth(string baseUrl)
    {
        try
        {
            var response = await ApiGet($"{baseUrl}/health").ConfigureAwait(false);
            return response.StatusCode == 200 &&
                   response.TryGetValue("ok", out var okValue) &&
                   okValue is bool { } ok &&
                   ok;
        }
        catch
        {
            return false;
        }
    }

    private static string SerializeBody(object body)
    {
        if (body is string text)
        {
            return text;
        }

        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            WriteJsonValue(writer, body);
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }

    private static void WriteJsonValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                return;
            case string s:
                writer.WriteStringValue(s);
                return;
            case bool b:
                writer.WriteBooleanValue(b);
                return;
            case int i:
                writer.WriteNumberValue(i);
                return;
            case long l:
                writer.WriteNumberValue(l);
                return;
            case double dbl:
                writer.WriteNumberValue(dbl);
                return;
            case float f:
                writer.WriteNumberValue(f);
                return;
            case decimal dec:
                writer.WriteNumberValue(dec);
                return;
            case short sh:
                writer.WriteNumberValue(sh);
                return;
            case byte bt:
                writer.WriteNumberValue(bt);
                return;
            case DateTime dateTime:
                writer.WriteStringValue(dateTime);
                return;
            case DateTimeOffset dateTimeOffset:
                writer.WriteStringValue(dateTimeOffset);
                return;
            case Guid guid:
                writer.WriteStringValue(guid);
                return;
        }

        if (value is Enum enumValue)
        {
            writer.WriteStringValue(enumValue.ToString());
            return;
        }

        if (value is IDictionary dictionary)
        {
            WriteDictionary(writer, dictionary);
            return;
        }

        if (value is IEnumerable enumerable and not string)
        {
            WriteArray(writer, enumerable);
            return;
        }

        WriteObject(writer, value);
    }

    private static void WriteDictionary(Utf8JsonWriter writer, IDictionary dictionary)
    {
        writer.WriteStartObject();
        foreach (DictionaryEntry entry in dictionary)
        {
            if (entry.Key is string key)
            {
                writer.WritePropertyName(key);
                WriteJsonValue(writer, entry.Value);
            }
        }

        writer.WriteEndObject();
    }

    private static void WriteArray(Utf8JsonWriter writer, IEnumerable enumerable)
    {
        writer.WriteStartArray();
        foreach (var item in enumerable)
        {
            WriteJsonValue(writer, item);
        }

        writer.WriteEndArray();
    }

    private static void WriteObject(Utf8JsonWriter writer, object value)
    {
        writer.WriteStartObject();
        var type = value.GetType();
        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!property.CanRead)
            {
                continue;
            }

            writer.WritePropertyName(property.Name);
            WriteJsonValue(writer, property.GetValue(value));
        }

        writer.WriteEndObject();
    }

    private static dynamic? TryParseDynamicJson(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(payload);
            return ConvertJsonElement(document.RootElement);
        }
        catch
        {
            return null;
        }
    }

    private static object? ConvertJsonElement(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => ConvertObject(element),
        JsonValueKind.Array => ConvertArray(element),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number when element.TryGetInt64(out var longValue) => longValue,
        JsonValueKind.Number => element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        _ => element.ToString()
    };

    private static IDictionary<string, object?> ConvertObject(JsonElement element)
    {
        IDictionary<string, object?> expando = new ExpandoObject();
        foreach (var property in element.EnumerateObject())
        {
            expando[property.Name] = ConvertJsonElement(property.Value);
        }

        return expando;
    }

    private static IList<object?> ConvertArray(JsonElement element)
    {
        var list = new List<object?>();
        foreach (var item in element.EnumerateArray())
        {
            list.Add(ConvertJsonElement(item));
        }

        return list;
    }
}

public sealed class ApiResponse
{
    public int StatusCode { get; set; }
    public string BodyRaw { get; set; } = string.Empty;
    public dynamic? Body { get; set; }
    public long ResponseTime { get; set; }

    public string? GetString(string key)
    {
        if (Body is IDictionary<string, object?> dict && dict.TryGetValue(key, out var value) && value is not null)
        {
            return value.ToString();
        }

        return null;
    }

    public T? GetValue<T>(string key)
    {
        if (Body is IDictionary<string, object?> dict && dict.TryGetValue(key, out var value) && value is T castValue)
        {
            return castValue;
        }

        return default;
    }

    public bool TryGetValue(string key, out object? value)
    {
        if (Body is IDictionary<string, object?> dict)
        {
            return dict.TryGetValue(key, out value);
        }

        value = null;
        return false;
    }

    internal static ApiResponse FromException(string message, long elapsedMilliseconds) => new()
    {
        StatusCode = 0,
        BodyRaw = message,
        Body = null,
        ResponseTime = elapsedMilliseconds
    };
}

public sealed class TestResult
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class TestRunner
{
    private readonly List<TestResult> _results = new();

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

        _results.Add(result);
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

        foreach (var result in _results)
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

public static class HttpClientFactory
{
    private static HttpClient? _client;

    public static HttpClient Create()
    {
        if (_client != null)
        {
            return _client;
        }

        _client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        return _client;
    }
}
