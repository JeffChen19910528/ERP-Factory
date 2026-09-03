using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrderApprovals.Events;

public sealed record SalesOrderApprovalCreated(Guid SalesOrderApprovalId, Guid TenantId, Guid CompanyId, Guid SalesOrderId) : DomainEvent;

public sealed record ApprovalStepDecided(Guid SalesOrderApprovalId, int StepNumber, ApprovalDecision Decision, Guid ApproverId) : DomainEvent;

public sealed record SalesOrderApprovalLevelAdvanced(Guid SalesOrderApprovalId, int NewLevel) : DomainEvent;

public sealed record SalesOrderApprovalCompleted(Guid SalesOrderApprovalId, Guid SalesOrderId) : DomainEvent;

public sealed record SalesOrderApprovalRejected(Guid SalesOrderApprovalId, Guid SalesOrderId, string Reason) : DomainEvent;

public sealed record SalesOrderApprovalRecalled(Guid SalesOrderApprovalId, Guid SalesOrderId) : DomainEvent;

public sealed record ApprovalStepDelegated(Guid SalesOrderApprovalId, int StepNumber, Guid FromApproverId, Guid ToApproverId) : DomainEvent;

public sealed record ApprovalStepEscalated(Guid SalesOrderApprovalId, int StepNumber, string? Reason) : DomainEvent;

public sealed record ApprovalStepTimedOut(Guid SalesOrderApprovalId, int StepNumber) : DomainEvent;

public sealed record SalesOrderApprovalResubmitted(Guid SalesOrderApprovalId, Guid SalesOrderId) : DomainEvent;

public sealed record SalesOrderApprovalOverridden(Guid SalesOrderApprovalId, Guid SalesOrderId, bool Approved, string Reason) : DomainEvent;
