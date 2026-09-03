using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;

public sealed record SearchTaxAccountMappingsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? TaxProfileId, bool? IsActive)
    : IQuery<PagedResult<TaxAccountMappingDto>>;

public interface ITaxAccountMappingSearchReadStore
{
    Task<PagedResult<TaxAccountMappingDto>> SearchAsync(SearchTaxAccountMappingsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchTaxAccountMappingsQueryHandler(ITaxAccountMappingSearchReadStore readStore)
    : IRequestHandler<SearchTaxAccountMappingsQuery, PagedResult<TaxAccountMappingDto>>
{
    public Task<PagedResult<TaxAccountMappingDto>> Handle(SearchTaxAccountMappingsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
