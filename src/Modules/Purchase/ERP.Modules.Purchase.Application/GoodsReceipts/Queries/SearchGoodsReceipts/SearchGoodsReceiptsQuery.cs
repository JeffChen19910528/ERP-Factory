using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.GoodsReceipts.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;

/// <summary>Filtered by purchaseOrderId, this search doubles as the "Receipt History" view for one
/// Purchase Order - no separate endpoint is needed (BA spec's "API Candidates" section).</summary>
public sealed record SearchGoodsReceiptsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? PurchaseOrderId) : IQuery<PagedResult<GoodsReceiptDto>>;

/// <summary>
/// One port backs both the Search query and the remaining-quantity computation
/// (GetReceivedQuantityAsync) - a single implementation, two call sites (the Create handler's own
/// validation step, and the remaining-lines read endpoint), mirroring Purchase Order's own
/// IPurchaseOrderSearchReadStore exactly.
/// </summary>
public interface IGoodsReceiptSearchReadStore
{
    Task<PagedResult<GoodsReceiptDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? purchaseOrderId, CancellationToken cancellationToken = default);

    /// <summary>Sums Quantity across every non-Cancelled GoodsReceiptLine for each requested
    /// SourcePurchaseOrderLineId, returning already-received quantity per line id (a missing key means
    /// zero received so far).</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> GetReceivedQuantityAsync(
        IReadOnlyCollection<Guid> purchaseOrderLineIds, CancellationToken cancellationToken = default);
}

public sealed class SearchGoodsReceiptsQueryHandler(IGoodsReceiptSearchReadStore readStore)
    : IRequestHandler<SearchGoodsReceiptsQuery, PagedResult<GoodsReceiptDto>>
{
    public Task<PagedResult<GoodsReceiptDto>> Handle(SearchGoodsReceiptsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.PurchaseOrderId, cancellationToken);
}
