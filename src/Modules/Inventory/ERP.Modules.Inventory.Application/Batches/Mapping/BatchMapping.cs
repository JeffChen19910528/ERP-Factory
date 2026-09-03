using ERP.Modules.Inventory.Application.Batches.Dtos;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;

namespace ERP.Modules.Inventory.Application.Batches.Mapping;

public static class BatchMapping
{
    public static BatchDto ToDto(this BatchAggregate batch) => new(
        batch.Id,
        batch.ProductId,
        batch.BatchNumber,
        batch.LotId,
        batch.ManufacturingDate,
        batch.ExpirationDate,
        batch.SupplierBatchNumber,
        batch.Status.ToString(),
        batch.Remark);
}
