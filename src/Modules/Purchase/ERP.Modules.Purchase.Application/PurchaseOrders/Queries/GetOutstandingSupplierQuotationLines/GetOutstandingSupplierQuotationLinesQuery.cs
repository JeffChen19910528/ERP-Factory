using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.SearchPurchaseOrders;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Queries.GetOutstandingSupplierQuotationLines;

public sealed record OutstandingSupplierQuotationLineDto(
    Guid SupplierQuotationLineId, Guid ProductId, decimal QuotedQuantity, decimal OrderedQuantity, decimal OutstandingQuantity);

public sealed record GetOutstandingSupplierQuotationLinesQuery(Guid SupplierQuotationId) : IQuery<IReadOnlyCollection<OutstandingSupplierQuotationLineDto>>;

/// <summary>
/// Backs the BA spec's `GET /api/v1/purchase/supplier-quotations/{id}/outstanding-lines` read endpoint - a
/// Buyer's view of how much of an Accepted Supplier Quotation remains available to order (Partial Order).
/// Read-only: nothing about running this query changes any Supplier Quotation's or Purchase Order's own
/// state (CQRS). Reuses the same IPurchaseOrderSearchReadStore.GetOrderedQuantityAsync the from-quotation
/// Create handler calls as its own validation step - one implementation, two call sites.
/// </summary>
public sealed class GetOutstandingSupplierQuotationLinesQueryHandler(
    ISupplierQuotationRepository supplierQuotationRepository,
    IPurchaseOrderSearchReadStore purchaseOrderSearchReadStore,
    ICurrentUserContext currentUser) : IRequestHandler<GetOutstandingSupplierQuotationLinesQuery, IReadOnlyCollection<OutstandingSupplierQuotationLineDto>>
{
    public async Task<IReadOnlyCollection<OutstandingSupplierQuotationLineDto>> Handle(
        GetOutstandingSupplierQuotationLinesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var quotation = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        quotation.EnsureBelongsToCompany(companyId);

        var lineIds = quotation.Lines.Select(l => l.Id).ToArray();
        var orderedByLineId = await purchaseOrderSearchReadStore.GetOrderedQuantityAsync(lineIds, cancellationToken);

        return quotation.Lines
            .Select(l =>
            {
                var ordered = orderedByLineId.GetValueOrDefault(l.Id, 0m);
                return new OutstandingSupplierQuotationLineDto(l.Id, l.ProductId, l.Quantity, ordered, l.Quantity - ordered);
            })
            .ToArray();
    }
}
