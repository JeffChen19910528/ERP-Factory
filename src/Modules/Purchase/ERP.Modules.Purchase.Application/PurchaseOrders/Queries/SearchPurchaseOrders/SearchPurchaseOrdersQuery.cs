using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;

public sealed record SearchPurchaseOrdersQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? SupplierId, Guid? SourceSupplierQuotationId) : IQuery<PagedResult<PurchaseOrderDto>>;

/// <summary>
/// One port backs both the Search query and the outstanding-quantity computation
/// (GetOutstandingQuantityAsync) - a single implementation, two call sites (a from-quotation Create's own
/// validation step, and the BA spec's outstanding-lines read endpoint), never two copies of the summation
/// logic (see docs/specifications/usecases/purchase/PurchaseOrder.md's "Architecture Notes" section).
/// </summary>
public interface IPurchaseOrderSearchReadStore
{
    Task<PagedResult<PurchaseOrderDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? supplierId, Guid? sourceSupplierQuotationId, CancellationToken cancellationToken = default);

    /// <summary>Sums Quantity across every non-Cancelled PurchaseOrderLine for each requested
    /// SourceSupplierQuotationLineId, returning already-ordered quantity per line id (lines with none
    /// ordered yet are simply absent from the result - callers treat a missing key as zero already
    /// ordered).</summary>
    Task<IReadOnlyDictionary<Guid, decimal>> GetOrderedQuantityAsync(
        IReadOnlyCollection<Guid> supplierQuotationLineIds, CancellationToken cancellationToken = default);
}

public sealed class SearchPurchaseOrdersQueryHandler(IPurchaseOrderSearchReadStore readStore)
    : IRequestHandler<SearchPurchaseOrdersQuery, PagedResult<PurchaseOrderDto>>
{
    public Task<PagedResult<PurchaseOrderDto>> Handle(SearchPurchaseOrdersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.SupplierId, request.SourceSupplierQuotationId, cancellationToken);
}
