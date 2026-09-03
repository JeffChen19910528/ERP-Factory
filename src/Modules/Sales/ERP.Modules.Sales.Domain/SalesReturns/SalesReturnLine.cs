using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.SalesReturns;

public sealed class SalesReturnLine : Entity<Guid>
{
    public Guid SalesReturnId { get; private set; }

    public Guid SalesOrderLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public string? Reason { get; private set; }

    public decimal LineTotal { get; private set; }

    private SalesReturnLine()
    {
    }

    internal SalesReturnLine(Guid salesReturnId, Guid salesOrderLineId, Guid productId, decimal quantity, decimal unitPrice, string? reason)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("SALES_RETURN_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("SALES_RETURN_LINE_PRICE_INVALID", "Price must be zero or greater.");
        }

        SalesReturnId = salesReturnId;
        SalesOrderLineId = salesOrderLineId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Reason = reason;
        LineTotal = Quantity * UnitPrice;
    }
}
