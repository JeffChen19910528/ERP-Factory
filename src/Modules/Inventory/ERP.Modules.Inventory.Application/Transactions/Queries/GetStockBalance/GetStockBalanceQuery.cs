using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Transactions.Queries.GetStockBalance;

/// <summary>Stock Balance Calculation - a Product/Warehouse's on-hand/reserved/available quantity, summed
/// across every lot-scoped StockItem row, not one lot's own already-computed AvailableQuantity. Read-only
/// (CQRS) - no StockItem is loaded as a tracked aggregate for this query.</summary>
public sealed record GetStockBalanceQuery(Guid CompanyId, Guid ProductId, Guid WarehouseId) : IQuery<StockBalanceDto>;

public interface IStockBalanceReadStore
{
    Task<StockBalanceDto> GetBalanceAsync(Guid companyId, Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);
}

public sealed class GetStockBalanceQueryHandler(IStockBalanceReadStore readStore) : IRequestHandler<GetStockBalanceQuery, StockBalanceDto>
{
    public Task<StockBalanceDto> Handle(GetStockBalanceQuery request, CancellationToken cancellationToken) =>
        readStore.GetBalanceAsync(request.CompanyId, request.ProductId, request.WarehouseId, cancellationToken);
}
