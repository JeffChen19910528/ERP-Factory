using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Queries.SearchSupplierQuotations;

public sealed record SearchSupplierQuotationsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? RfqId, Guid? SupplierId) : IQuery<PagedResult<SupplierQuotationDto>>;

public interface ISupplierQuotationSearchReadStore
{
    Task<PagedResult<SupplierQuotationDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? rfqId, Guid? supplierId, CancellationToken cancellationToken = default);
}

public sealed class SearchSupplierQuotationsQueryHandler(ISupplierQuotationSearchReadStore readStore)
    : IRequestHandler<SearchSupplierQuotationsQuery, PagedResult<SupplierQuotationDto>>
{
    public Task<PagedResult<SupplierQuotationDto>> Handle(SearchSupplierQuotationsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.RfqId, request.SupplierId, cancellationToken);
}
