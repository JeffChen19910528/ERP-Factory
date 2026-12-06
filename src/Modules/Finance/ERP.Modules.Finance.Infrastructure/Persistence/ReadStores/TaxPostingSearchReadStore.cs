using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Mapping;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxPostings;
using Microsoft.EntityFrameworkCore;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class TaxPostingSearchReadStore(FinanceDbContext dbContext) : ITaxPostingSearchReadStore
{
    public async Task<PagedResult<TaxPostingDto>> SearchAsync(SearchTaxPostingsQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var postings = dbContext.TaxPostings.AsNoTracking().Where(p => p.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            postings = postings.Where(p => p.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<TaxPostingStatus>(query.Status, true, out var status))
        {
            postings = postings.Where(p => p.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Direction) && Enum.TryParse<TaxDirection>(query.Direction, true, out var direction))
        {
            postings = postings.Where(p => p.Direction == direction);
        }

        if (!string.IsNullOrWhiteSpace(query.SourceReferenceType))
        {
            postings = postings.Where(p => p.SourceReferenceType == query.SourceReferenceType);
        }

        if (query.SourceReferenceId.HasValue)
        {
            postings = postings.Where(p => p.SourceReferenceId == query.SourceReferenceId.Value);
        }

        var totalCount = await postings.CountAsync(cancellationToken);
        var page = await postings
            .OrderByDescending(p => p.CreatedAt)
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TaxPostingDto>(page.Select(p => p.ToDto()).ToList(), parameters.Page, parameters.PageSize, totalCount);
    }
}
