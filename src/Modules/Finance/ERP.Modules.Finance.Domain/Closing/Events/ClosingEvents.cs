using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Closing.Events;

public sealed record PeriodClosingCreated(Guid PeriodClosingId, Guid TenantId, Guid CompanyId, Guid FiscalPeriodId, ClosingType ClosingType) : DomainEvent;

public sealed record PeriodClosingSubmitted(Guid PeriodClosingId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record PeriodClosingApproved(Guid PeriodClosingId) : DomainEvent;

public sealed record PeriodClosingRejected(Guid PeriodClosingId, string Reason) : DomainEvent;

public sealed record PeriodClosingExecuted(Guid PeriodClosingId, Guid FiscalPeriodId, ClosingType ClosingType) : DomainEvent;

public sealed record YearEndClosingCreated(Guid YearEndClosingId, Guid TenantId, Guid CompanyId, Guid FiscalYearId, ClosingType ClosingType) : DomainEvent;

public sealed record YearEndClosingSubmitted(Guid YearEndClosingId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record YearEndClosingApproved(Guid YearEndClosingId) : DomainEvent;

public sealed record YearEndClosingRejected(Guid YearEndClosingId, string Reason) : DomainEvent;

public sealed record YearEndClosingExecuted(Guid YearEndClosingId, Guid FiscalYearId, ClosingType ClosingType) : DomainEvent;
