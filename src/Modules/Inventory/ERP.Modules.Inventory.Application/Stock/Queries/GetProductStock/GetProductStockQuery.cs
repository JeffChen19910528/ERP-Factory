using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Stock.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Stock.Queries.GetProductStock;

/// <summary>Backs the "Warehouse Allocation View" / "Lot / Batch Selection" frontend requirements -
/// every stock lot for a Product at a Warehouse, so a user can see what is available to reserve
/// against before/while reserving.</summary>
public sealed record GetProductStockQuery(Guid CompanyId, Guid ProductId, Guid? WarehouseId) : IQuery<IReadOnlyCollection<StockItemDto>>;

public interface IStockReadStore
{
    Task<IReadOnlyCollection<StockItemDto>> GetForProductAsync(Guid companyId, Guid productId, Guid? warehouseId, CancellationToken cancellationToken = default);
}

public sealed class GetProductStockQueryHandler(IStockReadStore readStore)
    : IRequestHandler<GetProductStockQuery, IReadOnlyCollection<StockItemDto>>
{
    public Task<IReadOnlyCollection<StockItemDto>> Handle(GetProductStockQuery request, CancellationToken cancellationToken) =>
        readStore.GetForProductAsync(request.CompanyId, request.ProductId, request.WarehouseId, cancellationToken);
}
