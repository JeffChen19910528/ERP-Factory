using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Transactions.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Transactions.Queries.SearchInventoryTransactions;

/// <summary>Reads the Inventory Stock Ledger - filterable by Product/Warehouse/source document. Read-only;
/// nothing about running this query ever mutates a ledger entry (it is append-only by design).</summary>
public sealed record SearchInventoryTransactionsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? ProductId, Guid? WarehouseId, string? ReferenceType,
    Guid? ReferenceId) : IQuery<PagedResult<InventoryTransactionDto>>;

public interface IInventoryTransactionSearchReadStore
{
    Task<PagedResult<InventoryTransactionDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, Guid? warehouseId, string? referenceType,
        Guid? referenceId, CancellationToken cancellationToken = default);
}

public sealed class SearchInventoryTransactionsQueryHandler(IInventoryTransactionSearchReadStore readStore)
    : IRequestHandler<SearchInventoryTransactionsQuery, PagedResult<InventoryTransactionDto>>
{
    public Task<PagedResult<InventoryTransactionDto>> Handle(SearchInventoryTransactionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.ProductId, request.WarehouseId, request.ReferenceType, request.ReferenceId, cancellationToken);
}
