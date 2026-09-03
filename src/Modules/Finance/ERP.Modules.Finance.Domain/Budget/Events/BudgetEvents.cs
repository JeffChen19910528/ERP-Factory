using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Budget.Events;

public sealed record BudgetDefinitionCreated(
    Guid BudgetDefinitionId, Guid TenantId, Guid CompanyId, Guid FiscalYearId, Guid BudgetVersionId, int VersionNumber) : DomainEvent;

public sealed record BudgetLineAdded(
    Guid BudgetDefinitionId, Guid BudgetVersionId, Guid BudgetLineId, Guid AccountId, Guid FiscalPeriodId, decimal Amount) : DomainEvent;

public sealed record BudgetLinesAllocated(
    Guid BudgetDefinitionId, Guid BudgetVersionId, int LineCount, decimal TotalAmount) : DomainEvent;

public sealed record BudgetDefinitionSubmitted(Guid BudgetDefinitionId, Guid BudgetVersionId) : DomainEvent;

public sealed record BudgetDefinitionWorkflowInstanceAttached(Guid BudgetDefinitionId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record BudgetDefinitionApproved(Guid BudgetDefinitionId, Guid BudgetVersionId) : DomainEvent;

public sealed record BudgetDefinitionRejected(Guid BudgetDefinitionId, Guid BudgetVersionId, string Reason) : DomainEvent;

public sealed record BudgetVersionFrozen(Guid BudgetDefinitionId, Guid BudgetVersionId) : DomainEvent;

public sealed record BudgetRevisionCreated(
    Guid BudgetDefinitionId, Guid SupersededVersionId, Guid NewVersionId, int NewVersionNumber) : DomainEvent;
