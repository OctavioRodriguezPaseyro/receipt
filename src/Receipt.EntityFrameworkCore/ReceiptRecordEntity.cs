namespace Receipt.EntityFrameworkCore;

public sealed class ReceiptRecordEntity
{
    public Guid Id { get; init; }

    public string OperationName { get; init; } = default!;
    public string ScopeKey { get; init; } = default!;
    public string IdempotencyKey { get; init; } = default!;
    public string FingerprintHash { get; init; } = default!;

    public ReceiptStatus Status { get; set; }

    public int? ResponseStatusCode { get; set; }
    public string? ResponseHeadersJson { get; set; }
    public string? ResponseBodyJson { get; set; }
    public string? ResponseContentType { get; set; }

    public string? PrimaryResourceType { get; set; }
    public string? PrimaryResourceId { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; init; }

    public string? ErrorCode { get; set; }
    public string? ErrorJson { get; set; }

    public List<ReceiptConsequenceEntity> Consequences { get; init; } = [];
}
