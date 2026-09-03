using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.InvoiceRequests;

public sealed class InvoiceRequestLine : Entity<Guid>
{
    public Guid InvoiceRequestId { get; private set; }

    public Guid SalesOrderLineId { get; private set; }

    public Guid ProductId { get; private set; }

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal LineAmount { get; private set; }

    private InvoiceRequestLine()
    {
    }

    internal InvoiceRequestLine(Guid invoiceRequestId, Guid salesOrderLineId, Guid productId, decimal quantity, decimal unitPrice)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("INVOICE_REQUEST_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("INVOICE_REQUEST_LINE_PRICE_INVALID", "Price must be zero or greater.");
        }

        InvoiceRequestId = invoiceRequestId;
        SalesOrderLineId = salesOrderLineId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineAmount = Quantity * UnitPrice;
    }
}
