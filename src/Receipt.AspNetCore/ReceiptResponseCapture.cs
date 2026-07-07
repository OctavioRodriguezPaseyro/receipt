using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Receipt.AspNetCore;

public static class ReceiptResponseCapture
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static CapturedResponse Capture(object? result)
    {
        var statusCode = (result as IStatusCodeHttpResult)?.StatusCode ?? 200;
        string? bodyJson = null;

        if (result is IValueHttpResult { Value: { } value })
        {
            bodyJson = JsonSerializer.Serialize(value, JsonOptions);
        }

        var location = TryGetLocation(result);
        Dictionary<string, string>? headers = null;
        if (!string.IsNullOrEmpty(location))
        {
            headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Location"] = location,
            };
        }

        return new CapturedResponse(statusCode, bodyJson, "application/json", headers);
    }

    public static IResult BuildReplayResult(CapturedResponse response, HttpContext httpContext)
    {
        object? body = null;
        if (response.BodyJson is not null)
        {
            body = JsonSerializer.Deserialize<JsonElement>(response.BodyJson);
        }

        if (response.Headers?.TryGetValue("Location", out var location) == true)
        {
            httpContext.Response.Headers["Location"] = location;
        }

        return Results.Json(body, statusCode: response.StatusCode);
    }

    private static string? TryGetLocation(object? result) =>
        result switch
        {
            Created created => created.Location,
            _ when IsGenericCreated(result, out var location) => location,
            _ => null,
        };

    private static bool IsGenericCreated(object? result, out string? location)
    {
        location = null;
        if (result is null)
        {
            return false;
        }

        var type = result.GetType();
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Created<>))
        {
            location = type.GetProperty("Location")?.GetValue(result) as string;
            return true;
        }

        return false;
    }
}
