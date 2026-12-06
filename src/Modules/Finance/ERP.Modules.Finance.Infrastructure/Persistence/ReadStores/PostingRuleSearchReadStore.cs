using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.PostingRules.Dtos;
using ERP.Modules.Finance.Application.PostingRules.Mapping;
using ERP.Modules.Finance.Application.PostingRules.Queries.SearchPostingRules;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class PostingRuleSearchReadStore(FinanceDbContext dbContext) : IPostingRuleSearchReadStore
{
    public async Task<PagedResult<PostingRuleDto>> SearchAsync(SearchPostingRulesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var rules = dbContext.PostingRules.AsNoTracking().Where(r => r.CompanyId == query.CompanyId).AsQueryable();

        if (query.IsActive.HasValue)
        {
            rules = rules.Where(r => r.IsActive == query.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            rules = rules.Where(r => r.EventType.Contains(keyword));
        }

        var totalCount = await rules.LongCountAsync(cancellationToken);

        var materialized = await rules.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(r => r.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(r => r.ToDto()).ToList();

        return new PagedResult<PostingRuleDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
