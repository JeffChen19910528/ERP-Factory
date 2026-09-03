using MediatR;

namespace ERP.BuildingBlocks.Application.Auditing;

/// <summary>Published after an auditable command succeeds. Consumed by the Audit module only.</summary>
public sealed record AuditEntryRequested(
    Guid TenantId,
    Guid? CompanyId,
    Guid ActorId,
    string ActorName,
    string ModuleName,
    string EntityName,
    string? EntityId,
    string Action,
    DateTimeOffset OccurredAt) : INotification;
