using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Sales.Domain.SalesOrders;

/// <summary>
/// Child entity per docs/specifications/usecases/sales/CreateSalesOrder.md's Line Input (Product,
/// Quantity, Unit, Price, Discount, Tax, Warehouse, Remark) and Business Rules (Quantity > 0,
/// Price >= 0, Discount 0-100, Products cannot repeat). TaxAmount defaults to 0 and is populated by
/// ApplyTax() once the Application layer resolves the rate from the Tax module's GetRateAsOf API
/// (see module README's "Tax integration" section).
/// </summary>
public sealed class SalesOrderLine : Entity<Guid>
{
    public Guid SalesOrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public Percentage DiscountPercentage { get; private set; } = null!;

    public Guid? TaxProfileId { get; private set; }

    public decimal TaxAmount { get; private set; }

    public Guid? LineWarehouseId { get; private set; }

    public string? Remark { get; private set; }

    public decimal LineTotal { get; private set; }

    private SalesOrderLine()
    {
    }

    internal SalesOrderLine(
        Guid salesOrderId, Guid productId, decimal quantity, decimal unitPrice, decimal discountPercentage,
        Guid? taxProfileId, Guid? lineWarehouseId, string? remark)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("SALES_ORDER_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("SALES_ORDER_LINE_PRICE_INVALID", "Price must be zero or greater.");
        }

        if (discountPercentage is < 0 or > 100)
        {
            throw new DomainException("SALES_ORDER_LINE_DISCOUNT_INVALID", "Discount must be between 0 and 100.");
        }

        SalesOrderId = salesOrderId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercentage = Percentage.Create(discountPercentage);
        TaxProfileId = taxProfileId;
        TaxAmount = 0m;
        LineWarehouseId = lineWarehouseId;
        Remark = remark;
        LineTotal = Quantity * UnitPrice * (1 - DiscountPercentage.Value / 100m);
    }

    /// <summary>Called by the Application layer after resolving the tax rate via the Tax module's
    /// GetRateAsOf public read API (docs/knowledge/sales/sales-domain-knowledge.md: "Tax calculated
    /// after discounts... Sales only requests tax calculation").</summary>
    internal void ApplyTax(decimal taxAmount)
    {
        if (taxAmount < 0)
        {
            throw new DomainException("SALES_ORDER_LINE_TAX_INVALID", "Tax amount cannot be negative.");
        }

        TaxAmount = taxAmount;
    }
}
