using ERP.SharedKernel.Domain;

namespace ERP.Modules.Audit.Infrastructure.Persistence;

/// <summary>AuditLog raises no domain events (it is the terminal record of an action, not a source of further reaction) - a plain commit is enough.</summary>
public sealed class AuditUnitOfWork(AuditDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
