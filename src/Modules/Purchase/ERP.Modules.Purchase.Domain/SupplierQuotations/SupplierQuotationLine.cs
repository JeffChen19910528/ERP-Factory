using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.SupplierQuotations;

/// <summary>
/// Child entity. Line pricing follows the platform's existing fixed order (Price -> Discount -> Tax ->
/// Total, mirroring Sales' own QuotationLine), Tax omitted from LineTotal itself - TaxProfileId is a frozen
/// reference resolved to an actual rate only at comparison/read time (ITaxProfileService.GetRateAsOfAsync),
/// never baked into this stored value, since tax rates can legitimately change and the comparison always
/// wants the rate effective as of the comparison date. Populated only at Create time (or Revision replay) -
/// never mutated afterward, matching RfqLine's own "only ever added at Create" precedent.
/// </summary>
public sealed class SupplierQuotationLine : Entity<Guid>
{
    public Guid SupplierQuotationId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal DiscountPercentage { get; private set; }

    public Guid? TaxProfileId { get; private set; }

    public decimal LineTotal { get; private set; }

    private SupplierQuotationLine()
    {
    }

    internal SupplierQuotationLine(
        Guid supplierQuotationId, Guid productId, decimal quantity, decimal unitPrice, decimal discountPercentage,
        Guid? taxProfileId)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("SUPPLIER_QUOTATION_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("SUPPLIER_QUOTATION_LINE_PRICE_INVALID", "Unit price cannot be negative.");
        }

        if (discountPercentage is < 0 or > 100)
        {
            throw new DomainException("SUPPLIER_QUOTATION_LINE_DISCOUNT_INVALID", "Discount must be between 0 and 100.");
        }

        SupplierQuotationId = supplierQuotationId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercentage = discountPercentage;
        TaxProfileId = taxProfileId;
        LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage / 100m);
    }
}
