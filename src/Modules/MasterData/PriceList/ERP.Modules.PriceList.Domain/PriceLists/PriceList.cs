using ERP.Modules.PriceList.Domain.PriceLists.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.PriceList.Domain.PriceLists;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture (see Customer/README.md).
/// CurrencyId and each item's ProductId are opaque Guids - Currency and Product are separate Master
/// Data modules and are not validated here (same deferred-cross-module-validation pattern used
/// throughout this phase).
/// </summary>
public sealed class PriceList : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<PriceListItem> _items = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public PriceListType Type { get; private set; }

    public Guid CurrencyId { get; private set; }

    public PriceListStatus Status { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    public IReadOnlyCollection<PriceListItem> Items => _items.AsReadOnly();

    private PriceList()
    {
    }

    private PriceList(
        Guid id, Guid tenantId, Guid companyId, string code, string name, PriceListType type, Guid currencyId,
        DateOnly effectiveFrom, DateOnly? effectiveTo, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        CurrencyId = currencyId;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Status = PriceListStatus.Draft;
        MarkCreated(createdBy);
    }

    public static PriceList Create(
        Guid tenantId, Guid companyId, string code, string name, PriceListType type, Guid currencyId,
        DateOnly effectiveFrom, DateOnly? effectiveTo, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PRICE_LIST_CODE_REQUIRED", "Price list code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("PRICE_LIST_NAME_REQUIRED", "Price list name is required.");
        }

        if (effectiveTo is { } to && to < effectiveFrom)
        {
            throw new DomainException("PRICE_LIST_EFFECTIVE_RANGE_INVALID", "Effective-to date cannot be before effective-from date.");
        }

        var priceList = new PriceList(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, currencyId, effectiveFrom, effectiveTo, createdBy);

        priceList.RaiseDomainEvent(new PriceListCreated(priceList.Id, priceList.TenantId, priceList.CompanyId, priceList.Code, priceList.Name));
        return priceList;
    }

    public void Update(string name, DateOnly effectiveFrom, DateOnly? effectiveTo, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("PRICE_LIST_NAME_REQUIRED", "Price list name is required.");
        }

        if (effectiveTo is { } to && to < effectiveFrom)
        {
            throw new DomainException("PRICE_LIST_EFFECTIVE_RANGE_INVALID", "Effective-to date cannot be before effective-from date.");
        }

        Name = name.Trim();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PriceListUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (PriceListStatus.Draft or PriceListStatus.Inactive))
        {
            throw new BusinessRuleViolationException("PRICE_LIST_INVALID_TRANSITION", "Only a Draft or Inactive price list can become Active.");
        }

        Status = PriceListStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PriceListActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != PriceListStatus.Active)
        {
            throw new BusinessRuleViolationException("PRICE_LIST_INVALID_TRANSITION", "Only an Active price list can become Inactive.");
        }

        Status = PriceListStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PriceListDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != PriceListStatus.Inactive)
        {
            throw new BusinessRuleViolationException("PRICE_LIST_INVALID_TRANSITION", "Only an Inactive price list can be archived.");
        }

        Status = PriceListStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new PriceListArchived(Id));
    }

    public bool IsUsable(DateOnly asOf) =>
        Status == PriceListStatus.Active && EffectiveFrom <= asOf && (EffectiveTo == null || EffectiveTo >= asOf);

    public void AddItem(Guid productId, decimal unitPrice, decimal minQuantity, Guid actorId)
    {
        if (unitPrice < 0)
        {
            throw new DomainException("PRICE_LIST_ITEM_PRICE_INVALID", "Unit price cannot be negative.");
        }

        if (minQuantity < 0)
        {
            throw new DomainException("PRICE_LIST_ITEM_QUANTITY_INVALID", "Minimum quantity cannot be negative.");
        }

        if (_items.Any(i => i.ProductId == productId && i.MinQuantity == minQuantity))
        {
            throw new BusinessRuleViolationException(
                "PRICE_LIST_ITEM_DUPLICATE", "A price already exists for this product at this quantity break.");
        }

        _items.Add(new PriceListItem(Id, productId, unitPrice, minQuantity));
        MarkUpdated(actorId);
        RaiseDomainEvent(new PriceListItemAdded(Id, productId, unitPrice));
    }

    public void ChangeItemPrice(Guid productId, decimal minQuantity, decimal newUnitPrice, Guid actorId)
    {
        if (newUnitPrice < 0)
        {
            throw new DomainException("PRICE_LIST_ITEM_PRICE_INVALID", "Unit price cannot be negative.");
        }

        var item = _items.FirstOrDefault(i => i.ProductId == productId && i.MinQuantity == minQuantity)
            ?? throw new EntityNotFoundException("PriceListItem", productId);

        item.ChangePrice(newUnitPrice);
        MarkUpdated(actorId);
        RaiseDomainEvent(new PriceListItemPriceChanged(Id, productId, newUnitPrice));
    }

    /// <summary>Best matching price for a quantity - the highest quantity-break threshold at or below the requested quantity (sales-domain-knowledge.md Pricing Strategy).</summary>
    public PriceListItem? GetPrice(Guid productId, decimal quantity) =>
        _items
            .Where(i => i.ProductId == productId && i.MinQuantity <= quantity)
            .OrderByDescending(i => i.MinQuantity)
            .FirstOrDefault();
}
