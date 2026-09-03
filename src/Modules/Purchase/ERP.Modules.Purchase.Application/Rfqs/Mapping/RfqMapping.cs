using ERP.Modules.Purchase.Application.Rfqs.Dtos;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using RfqEntity = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.Application.Rfqs.Mapping;

public static class RfqMapping
{
    public static RfqDto ToDto(this RfqEntity rfq)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var effectiveStatus = RfqEffectiveStatusCalculator.Compute(rfq.Status, rfq.ExpirationDate, today);

        return new RfqDto(
            rfq.Id,
            rfq.Code,
            rfq.PreviousRfqId,
            rfq.ExpirationDate,
            rfq.Remark,
            effectiveStatus.ToString(),
            rfq.SourceRequests.Select(s => s.PurchaseRequestId).ToArray(),
            rfq.Lines.Select(l => new RfqLineDto(l.Id, l.ProductId, l.Description, l.Quantity, l.WarehouseId)).ToArray(),
            rfq.Suppliers.Select(s => new RfqSupplierDto(s.Id, s.SupplierId, s.InvitedAt)).ToArray());
    }
}
