using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Organization.Application.Companies.Dtos;
using ERP.Modules.Organization.Application.Companies.Queries.SearchCompanies;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Organization.Infrastructure.Persistence.ReadStores;

public sealed class CompanySearchReadStore(OrganizationDbContext dbContext) : ICompanySearchReadStore
{
    public async Task<PagedResult<CompanyDto>> SearchAsync(
        Guid tenantId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Companies.AsNoTracking().Where(c => c.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(c => c.Code.Contains(keyword) || c.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(c => c.Code) : query.OrderBy(c => c.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => query.OrderBy(c => c.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var companies = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = companies.Select(c => new CompanyDto(
            c.Id, c.Code, c.Name, c.ShortName, c.EnglishName, c.BusinessNumber, c.TaxNumber,
            c.CurrencyId, c.LanguageId, c.CountryId, c.TimezoneId, c.Status.ToString())).ToList();

        return new PagedResult<CompanyDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
