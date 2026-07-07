namespace Receipt.EntityFrameworkCore;

public sealed class ReceiptConsequenceEntity
{
    public Guid Id { get; init; }
    public Guid ReceiptId { get; init; }

    public string Kind { get; init; } = default!;
    public string? TypeName { get; init; }
    public string? Code { get; init; }
    public string? Resource { get; init; }
    public string? ConsequenceId { get; init; }
    public string? PayloadJson { get; init; }

    public string Status { get; set; } = default!;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; set; }

    public ReceiptRecordEntity Receipt { get; init; } = default!;
}
