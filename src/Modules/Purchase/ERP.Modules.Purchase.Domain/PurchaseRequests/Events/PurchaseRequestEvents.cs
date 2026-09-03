using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.PurchaseRequests.Events;

public sealed record PurchaseRequestCreated(Guid PurchaseRequestId, Guid TenantId, Guid CompanyId, string Code, Guid DepartmentId, string RequestedByName) : DomainEvent;

public sealed record PurchaseRequestSubmitted(Guid PurchaseRequestId) : DomainEvent;

public sealed record PurchaseRequestApproved(Guid PurchaseRequestId, Guid TenantId, string RequestedByName) : DomainEvent;

public sealed record PurchaseRequestRejected(Guid PurchaseRequestId, Guid TenantId, string RequestedByName, string Reason) : DomainEvent;

public sealed record PurchaseRequestCancelled(Guid PurchaseRequestId) : DomainEvent;
