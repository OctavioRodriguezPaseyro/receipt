namespace Receipt;

/// <summary>
/// Transaction lifecycle port. The runner owns <em>when</em> to begin,
/// save, and commit; the host adapter owns <em>how</em> (EF Core:
/// <c>DbContext.Database.BeginTransactionAsync</c> /
/// <c>DbContext.SaveChangesAsync</c>).
/// </summary>
public interface IUnitOfWork
{
    public Task BeginAsync(CancellationToken ct = default);
    public Task SaveChangesAsync(CancellationToken ct = default);
    public Task CommitAsync(CancellationToken ct = default);
    public Task RollbackAsync(CancellationToken ct = default);
}
