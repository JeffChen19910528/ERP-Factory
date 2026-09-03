using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.PostingRules.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.PostingRules.Queries.SearchPostingRules;

public sealed record SearchPostingRulesQuery(Guid CompanyId, PagedQueryParameters Parameters, bool? IsActive) : IQuery<PagedResult<PostingRuleDto>>;

public interface IPostingRuleSearchReadStore
{
    Task<PagedResult<PostingRuleDto>> SearchAsync(SearchPostingRulesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchPostingRulesQueryHandler(IPostingRuleSearchReadStore readStore)
    : IRequestHandler<SearchPostingRulesQuery, PagedResult<PostingRuleDto>>
{
    public Task<PagedResult<PostingRuleDto>> Handle(SearchPostingRulesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
