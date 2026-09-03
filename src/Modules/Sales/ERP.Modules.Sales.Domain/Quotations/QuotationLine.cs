using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.Quotations;

/// <summary>
/// Child entity. Line-level pricing follows docs/knowledge/sales/sales-domain-knowledge.md's fixed
/// order (Price -> Discount -> Promotion -> Tax -> Total). Promotion is out of scope for this phase
/// (no Rule Engine / Promotion module exists yet - see module README), so LineTotal here is
/// Quantity * UnitPrice * (1 - DiscountPercentage/100). TaxAmount is recorded as a placeholder
/// (0 until the Tax module's rate-resolution API is wired into Sales - also documented as deferred).
/// </summary>
public sealed class QuotationLine : Entity<Guid>
{
    public Guid QuotationId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal DiscountPercentage { get; private set; }

    public Guid? TaxProfileId { get; private set; }

    public decimal LineTotal { get; private set; }

    public string? Remark { get; private set; }

    private QuotationLine()
    {
    }

    internal QuotationLine(
        Guid quotationId, Guid productId, decimal quantity, decimal unitPrice, decimal discountPercentage,
        Guid? taxProfileId, string? remark)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("QUOTATION_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("QUOTATION_LINE_PRICE_INVALID", "Unit price cannot be negative.");
        }

        if (discountPercentage is < 0 or > 100)
        {
            throw new DomainException("QUOTATION_LINE_DISCOUNT_INVALID", "Discount must be between 0 and 100.");
        }

        QuotationId = quotationId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercentage = discountPercentage;
        TaxProfileId = taxProfileId;
        Remark = remark;
        LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage / 100m);
    }
}
