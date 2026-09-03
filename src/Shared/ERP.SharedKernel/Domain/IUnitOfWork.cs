namespace ERP.SharedKernel.Domain;

/// <summary>
/// One Aggregate, one Transaction (module-boundary-standard.md).
/// Commits a single module's DbContext changes and dispatches raised domain events after commit.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
