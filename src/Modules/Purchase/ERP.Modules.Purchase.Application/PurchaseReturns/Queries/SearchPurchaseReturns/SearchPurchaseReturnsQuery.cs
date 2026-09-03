using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseReturns.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;

public sealed record SearchPurchaseReturnsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? GoodsReceiptId) : IQuery<PagedResult<PurchaseReturnDto>>;

/// <summary>
/// One port backs both the Search query and the remaining-returnable-quantity computation
/// (GetReturnedQuantityAsync) - a single implementation, two call sites, mirroring Goods Receipt's own
/// IGoodsReceiptSearchReadStore exactly.
/// </summary>
public interface IPurchaseReturnSearchReadStore
{
    Task<PagedResult<PurchaseReturnDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? goodsReceiptId, CancellationToken cancellationToken = default);

    /// <summary>Sums Quantity across every non-Cancelled PurchaseReturnLine for each requested
    /// SourceGoodsReceiptLineId, returning already-returned quantity per line id (a missing key means zero
    /// returned so far).</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> GetReturnedQuantityAsync(
        IReadOnlyCollection<Guid> goodsReceiptLineIds, CancellationToken cancellationToken = default);
}

public sealed class SearchPurchaseReturnsQueryHandler(IPurchaseReturnSearchReadStore readStore)
    : IRequestHandler<SearchPurchaseReturnsQuery, PagedResult<PurchaseReturnDto>>
{
    public Task<PagedResult<PurchaseReturnDto>> Handle(SearchPurchaseReturnsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.GoodsReceiptId, cancellationToken);
}
