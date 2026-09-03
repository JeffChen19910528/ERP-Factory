using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Application.Companies.Dtos;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Queries.SearchCompanies;

public sealed record SearchCompaniesQuery(Guid TenantId, PagedQueryParameters Parameters) : IQuery<PagedResult<CompanyDto>>;

public interface ICompanySearchReadStore
{
    Task<PagedResult<CompanyDto>> SearchAsync(Guid tenantId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchCompaniesQueryHandler(ICompanySearchReadStore readStore)
    : IRequestHandler<SearchCompaniesQuery, PagedResult<CompanyDto>>
{
    public Task<PagedResult<CompanyDto>> Handle(SearchCompaniesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.Parameters, cancellationToken);
}
