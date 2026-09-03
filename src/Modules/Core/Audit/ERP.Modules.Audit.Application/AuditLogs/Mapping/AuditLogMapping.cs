using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using ERP.Modules.Audit.Domain.AuditLogs;

namespace ERP.Modules.Audit.Application.AuditLogs.Mapping;

public static class AuditLogMapping
{
    public static AuditLogDto ToDto(this AuditLog auditLog) => new(
        auditLog.Id,
        auditLog.CompanyId,
        auditLog.ActorId,
        auditLog.ActorName,
        auditLog.ModuleName,
        auditLog.EntityName,
        auditLog.EntityId,
        auditLog.Action,
        auditLog.OccurredAt);
}
