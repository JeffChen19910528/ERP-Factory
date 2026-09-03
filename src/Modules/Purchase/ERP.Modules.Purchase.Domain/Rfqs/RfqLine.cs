using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.Rfqs;

/// <summary>
/// Child entity. No pricing fields - identical reasoning to PurchaseRequestLine: RFQ only records what is
/// needed and how much, never a price (that is Supplier Quotation's job, out of scope this pass). Populated
/// only at Create time (or Revision replay) - never mutated afterward, matching PurchaseRequestLine's own
/// "only ever added at Create" precedent.
/// </summary>
public sealed class RfqLine : Entity<Guid>
{
    public Guid RfqId { get; private set; }

    public Guid ProductId { get; private set; }

    public string? Description { get; private set; }

    public decimal Quantity { get; private set; }

    public Guid WarehouseId { get; private set; }

    private RfqLine()
    {
    }

    internal RfqLine(Guid rfqId, Guid productId, string? description, decimal quantity, Guid warehouseId)
        : base(Guid.NewGuid())
    {
        if (quantity <= 0)
        {
            throw new DomainException("RFQ_LINE_QUANTITY_INVALID", "Quantity must be greater than zero.");
        }

        RfqId = rfqId;
        ProductId = productId;
        Description = description;
        Quantity = quantity;
        WarehouseId = warehouseId;
    }
}
