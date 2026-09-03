namespace ERP.Modules.Audit.Domain.AuditLogs;

/// <summary>
/// Deliberately narrower than the generic IRepository&lt;T,TId&gt; used elsewhere - AuditLog is
/// append-only, so there is no Update/Remove to expose (security-standard.md: "Audit records are
/// immutable").
/// </summary>
public interface IAuditLogRepository
{
    Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(AuditLog auditLog);
}
