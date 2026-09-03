namespace ERP.Modules.Audit.Application.AuditLogs.Dtos;

public sealed record AuditLogDto(
    Guid Id,
    Guid? CompanyId,
    Guid ActorId,
    string ActorName,
    string ModuleName,
    string EntityName,
    string? EntityId,
    string Action,
    DateTimeOffset OccurredAt);
