using ERP.Modules.Inventory.Application.Lots.Dtos;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;

namespace ERP.Modules.Inventory.Application.Lots.Mapping;

public static class LotMapping
{
    public static LotDto ToDto(this LotAggregate lot) => new(
        lot.Id,
        lot.ProductId,
        lot.LotNumber,
        lot.ManufacturingDate,
        lot.ExpirationDate,
        lot.SupplierLotNumber,
        lot.Status.ToString(),
        lot.Remark);
}
