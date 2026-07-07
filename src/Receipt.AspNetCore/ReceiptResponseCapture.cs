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

    public static byte[] SerializeOutcome(object? result)
    {
        var statusCode = (result as IStatusCodeHttpResult)?.StatusCode ?? 200;
        string? body = null;

        if (result is IValueHttpResult { Value: { } value })
        {
            body = JsonSerializer.Serialize(value, JsonOptions);
        }

        var location = TryGetLocation(result);

        var payload = new HttpOutcomePayload(statusCode, body, location);
        return JsonSerializer.SerializeToUtf8Bytes(payload);
    }

    public static IResult BuildReplayResult(CommandOutcome outcome, HttpContext httpContext)
    {
        var payload = JsonSerializer.Deserialize<HttpOutcomePayload>(outcome.Payload!)!;

        if (!string.IsNullOrEmpty(payload.Location))
        {
            httpContext.Response.Headers["Location"] = payload.Location;
        }

        object? body = payload.Body is not null
            ? JsonSerializer.Deserialize<JsonElement>(payload.Body)
            : null;

        return Results.Json(body, statusCode: payload.StatusCode);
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

    private sealed record HttpOutcomePayload(int StatusCode, string? Body, string? Location);
}
