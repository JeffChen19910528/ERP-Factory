using ERP.SharedKernel.Domain;

namespace ERP.Modules.Customer.Domain.Customers.Events;

public sealed record CustomerCreated(Guid CustomerId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record CustomerUpdated(Guid CustomerId) : DomainEvent;

public sealed record CustomerActivated(Guid CustomerId) : DomainEvent;

public sealed record CustomerBlocked(Guid CustomerId, string Reason) : DomainEvent;

public sealed record CustomerUnblocked(Guid CustomerId) : DomainEvent;

public sealed record CustomerDeactivated(Guid CustomerId) : DomainEvent;

public sealed record CustomerArchived(Guid CustomerId) : DomainEvent;

public sealed record CustomerCreditLimitChanged(Guid CustomerId, decimal NewCreditLimit) : DomainEvent;

public sealed record CustomerCreditRatingChanged(Guid CustomerId, CreditRating NewRating) : DomainEvent;
