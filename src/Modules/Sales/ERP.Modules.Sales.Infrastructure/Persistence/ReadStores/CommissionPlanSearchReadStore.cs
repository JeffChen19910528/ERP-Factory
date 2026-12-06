using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using ERP.Modules.Sales.Application.CommissionPlans.Queries.SearchCommissionPlans;
using Microsoft.EntityFrameworkCore;
using CommissionPlanStatus = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlanStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class CommissionPlanSearchReadStore(SalesDbContext dbContext) : ICommissionPlanSearchReadStore
{
    public async Task<PagedResult<CommissionPlanDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, string? code, Guid? salespersonId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CommissionPlans.AsNoTracking().Where(p => p.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<CommissionPlanStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(p => p.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            query = query.Where(p => p.Code == normalizedCode);
        }

        if (salespersonId is { } spid)
        {
            query = query.Where(p => p.SalespersonId == spid);
        }

        query = parameters.Sort switch
        {
            "priority" => parameters.Descending ? query.OrderByDescending(p => p.Priority) : query.OrderBy(p => p.Priority),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var plans = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = plans.Select(p => new CommissionPlanDto(
            p.Id, p.Code, p.Name, p.SalespersonId, p.SalespersonCategory, p.EffectiveFrom, p.EffectiveTo, p.Priority,
            p.Tiers.Select(t => new CommissionRateTierDto(t.FromAmount, t.ToAmount, t.RatePercentage)).ToArray(),
            p.Status.ToString(), p.Version, p.PreviousVersionId, p.RuleDefinitionId, p.CreatedAt
        )).ToList();

        return new PagedResult<CommissionPlanDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
