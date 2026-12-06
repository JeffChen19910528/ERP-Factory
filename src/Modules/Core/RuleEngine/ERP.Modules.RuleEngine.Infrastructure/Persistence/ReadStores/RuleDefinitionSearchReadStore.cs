using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Dtos;
using ERP.Modules.RuleEngine.Application.RuleDefinitions.Queries.SearchRuleDefinitions;
using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence.ReadStores;

public sealed class RuleDefinitionSearchReadStore(RuleEngineDbContext dbContext) : IRuleDefinitionSearchReadStore
{
    public async Task<PagedResult<RuleDefinitionDto>> SearchAsync(
        Guid tenantId,
        string? category,
        string? status,
        string? code,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.RuleDefinitions.AsNoTracking().Where(r => r.TenantId == tenantId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(r => r.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            query = query.Where(r => r.Code == code);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RuleDefinitionStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword) || r.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            "priority" => parameters.Descending ? query.OrderByDescending(r => r.Priority) : query.OrderBy(r => r.Priority),
            "createdAt" => parameters.Descending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt),
            _ => query.OrderBy(r => r.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var definitions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = definitions.Select(r => new RuleDefinitionDto(
            r.Id, r.Code, r.Name, r.Category, r.Description, r.Priority, r.Version, r.EffectiveFrom, r.EffectiveTo, r.Status.ToString(),
            r.Conditions.Select(c => new RuleConditionDto(c.Id, c.Field, c.Operator.ToString(), c.Value)).ToArray(),
            r.Actions.Select(a => new RuleActionDto(a.Id, a.ActionType, a.TargetField, a.Value)).ToArray()
        )).ToList();

        return new PagedResult<RuleDefinitionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
