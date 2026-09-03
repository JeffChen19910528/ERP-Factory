using ERP.SharedKernel.Domain;

namespace ERP.Modules.Product.Domain.Products.Events;

public sealed record ProductCreated(Guid ProductId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record ProductUpdated(Guid ProductId) : DomainEvent;

public sealed record ProductActivated(Guid ProductId) : DomainEvent;

public sealed record ProductDiscontinued(Guid ProductId) : DomainEvent;

public sealed record ProductArchived(Guid ProductId) : DomainEvent;

public sealed record ProductStandardCostChanged(Guid ProductId, decimal NewStandardCost) : DomainEvent;
