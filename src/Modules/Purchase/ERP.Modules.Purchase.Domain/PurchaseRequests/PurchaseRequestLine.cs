using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseRequests;

/// <summary>
/// Child entity. No pricing fields - a Purchase Request only records what is needed and how much,
/// never a price (that is RFQ/Supplier Quotation's job, out of scope this pass).
/// </summary>
public sealed class PurchaseRequestLine : Entity<Guid>
{
    public Guid PurchaseRequestId { get; private set; }

    public Guid ProductId { get; private set; }

    public string? Description { get; private set; }

    public decimal Quantity { get; private set; }

    public Guid WarehouseId { get; private set; }

    public string? Remark { get; private set; }

    private PurchaseRequestLine()
    {
    }

    internal PurchaseRequestLine(
        Guid purchaseRequestId, Guid productId, string? description, decimal quantity, Guid warehouseId, string? remark)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("PURCHASE_REQUEST_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        PurchaseRequestId = purchaseRequestId;
        ProductId = productId;
        Description = description;
        Quantity = quantity;
        WarehouseId = warehouseId;
        Remark = remark;
    }
}
