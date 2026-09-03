using ERP.SharedKernel.Domain;

namespace ERP.Modules.PriceList.Domain.PriceLists;

/// <summary>Child entity - a Product's price on this list, optionally with a quantity-break minimum (sales-domain-knowledge.md Pricing Strategy).</summary>
public sealed class PriceListItem : Entity<Guid>
{
    public Guid PriceListId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal MinQuantity { get; private set; }

    private PriceListItem()
    {
    }

    internal PriceListItem(Guid priceListId, Guid productId, decimal unitPrice, decimal minQuantity)
        : base(Guid.NewGuid())
    {
        PriceListId = priceListId;
        ProductId = productId;
        UnitPrice = unitPrice;
        MinQuantity = minQuantity;
    }

    internal void ChangePrice(decimal unitPrice) => UnitPrice = unitPrice;
}
