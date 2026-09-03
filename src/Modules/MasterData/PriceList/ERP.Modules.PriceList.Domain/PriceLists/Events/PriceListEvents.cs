using ERP.SharedKernel.Domain;

namespace ERP.Modules.PriceList.Domain.PriceLists.Events;

public sealed record PriceListCreated(Guid PriceListId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record PriceListUpdated(Guid PriceListId) : DomainEvent;

public sealed record PriceListActivated(Guid PriceListId) : DomainEvent;

public sealed record PriceListDeactivated(Guid PriceListId) : DomainEvent;

public sealed record PriceListArchived(Guid PriceListId) : DomainEvent;

public sealed record PriceListItemAdded(Guid PriceListId, Guid ProductId, decimal UnitPrice) : DomainEvent;

public sealed record PriceListItemPriceChanged(Guid PriceListId, Guid ProductId, decimal NewUnitPrice) : DomainEvent;
