namespace CasesApi;

public sealed class Case
{
    public Guid Id { get; init; }
    public string Title { get; init; } = default!;
    public string? Description { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
