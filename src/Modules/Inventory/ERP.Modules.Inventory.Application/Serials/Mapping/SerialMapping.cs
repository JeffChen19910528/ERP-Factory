using ERP.Modules.Inventory.Application.Serials.Dtos;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;

namespace ERP.Modules.Inventory.Application.Serials.Mapping;

public static class SerialMapping
{
    public static SerialDto ToDto(this SerialAggregate serial) => new(
        serial.Id,
        serial.ProductId,
        serial.SerialNumber,
        serial.LotId,
        serial.BatchId,
        serial.Status.ToString(),
        serial.Remark);
}
