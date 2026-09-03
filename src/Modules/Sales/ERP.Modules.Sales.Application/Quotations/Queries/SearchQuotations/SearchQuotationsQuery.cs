using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Quotations.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.Quotations.Queries.SearchQuotations;

public sealed record SearchQuotationsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<QuotationDto>>;

public interface IQuotationSearchReadStore
{
    Task<PagedResult<QuotationDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchQuotationsQueryHandler(IQuotationSearchReadStore readStore)
    : IRequestHandler<SearchQuotationsQuery, PagedResult<QuotationDto>>
{
    public Task<PagedResult<QuotationDto>> Handle(SearchQuotationsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
