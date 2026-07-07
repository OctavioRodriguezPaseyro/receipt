namespace CasesApi;

public sealed record CaseDto(Guid Id, string Title, string? Description, DateTimeOffset CreatedAt);
