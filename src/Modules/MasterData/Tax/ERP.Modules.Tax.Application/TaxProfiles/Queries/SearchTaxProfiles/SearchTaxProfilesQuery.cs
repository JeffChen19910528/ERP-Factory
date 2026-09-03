using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Tax.Application.TaxProfiles.Dtos;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Queries.SearchTaxProfiles;

public sealed record SearchTaxProfilesQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<TaxProfileDto>>;

public interface ITaxProfileSearchReadStore
{
    Task<PagedResult<TaxProfileDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchTaxProfilesQueryHandler(ITaxProfileSearchReadStore readStore)
    : IRequestHandler<SearchTaxProfilesQuery, PagedResult<TaxProfileDto>>
{
    public Task<PagedResult<TaxProfileDto>> Handle(SearchTaxProfilesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
