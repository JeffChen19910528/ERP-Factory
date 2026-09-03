using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Companies.Events;

public sealed record CompanyCreated(Guid CompanyId, Guid TenantId, string Code, string Name) : DomainEvent;

public sealed record CompanyUpdated(Guid CompanyId) : DomainEvent;

public sealed record CompanySubmittedForApproval(Guid CompanyId) : DomainEvent;

public sealed record CompanyActivated(Guid CompanyId) : DomainEvent;

public sealed record CompanySuspended(Guid CompanyId) : DomainEvent;

public sealed record CompanyDeactivated(Guid CompanyId) : DomainEvent;

public sealed record CompanyArchived(Guid CompanyId) : DomainEvent;

public sealed record CompanySettingChanged(Guid CompanyId, string Key) : DomainEvent;
