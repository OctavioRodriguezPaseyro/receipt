namespace Receipt;

public sealed record CapturedResponse(
    int StatusCode,
    string? BodyJson,
    string? ContentType,
    IReadOnlyDictionary<string, string>? Headers
);
