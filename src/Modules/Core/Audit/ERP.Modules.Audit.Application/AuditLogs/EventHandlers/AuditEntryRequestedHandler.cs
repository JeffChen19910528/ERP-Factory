using ERP.BuildingBlocks.Application.Auditing;
using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.SharedKernel.Domain;
using MediatR;

namespace ERP.Modules.Audit.Application.AuditLogs.EventHandlers;

/// <summary>
/// Audit module's side of the cross-module contract: AuditBehavior (in every module's MediatR
/// pipeline) publishes AuditEntryRequested after a successful IAuditableCommand; only this handler
/// persists it. No module writes to AuditLog directly (module-boundary-standard.md).
/// </summary>
public sealed class AuditEntryRequestedHandler(IAuditLogRepository repository, IUnitOfWork unitOfWork)
    : INotificationHandler<AuditEntryRequested>
{
    public async Task Handle(AuditEntryRequested notification, CancellationToken cancellationToken)
    {
        var auditLog = AuditLog.Record(
            notification.TenantId,
            notification.CompanyId,
            notification.ActorId,
            notification.ActorName,
            notification.ModuleName,
            notification.EntityName,
            notification.EntityId,
            notification.Action,
            notification.OccurredAt);

        repository.Add(auditLog);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
