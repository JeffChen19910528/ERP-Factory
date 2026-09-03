using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Accounts.Events;

public sealed record AccountCreated(Guid AccountId, Guid TenantId, Guid CompanyId, string AccountCode, AccountGroup AccountGroup) : DomainEvent;

public sealed record AccountUpdated(Guid AccountId) : DomainEvent;

public sealed record AccountReparented(Guid AccountId, Guid? PreviousParentAccountId, Guid? NewParentAccountId) : DomainEvent;

public sealed record AccountStatusChanged(Guid AccountId, AccountStatus PreviousStatus, AccountStatus NewStatus) : DomainEvent;

public sealed record AccountClosed(Guid AccountId, DateTimeOffset ClosingDate) : DomainEvent;
