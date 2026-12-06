using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Promotions.Dtos;
using ERP.Modules.Sales.Application.Promotions.Queries.SearchPromotions;
using Microsoft.EntityFrameworkCore;
using PromotionStatus = global::ERP.Modules.Sales.Domain.Promotions.PromotionStatus;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class PromotionSearchReadStore(SalesDbContext dbContext) : IPromotionSearchReadStore
{
    public async Task<PagedResult<PromotionDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, string? code, string? promotionType,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Promotions.AsNoTracking().Where(p => p.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<PromotionStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(p => p.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            var normalizedCode = code.Trim().ToUpperInvariant();
            query = query.Where(p => p.Code == normalizedCode);
        }

        if (!string.IsNullOrWhiteSpace(promotionType) && Enum.TryParse<PromotionType>(promotionType, ignoreCase: true, out var parsedType))
        {
            query = query.Where(p => p.PromotionType == parsedType);
        }

        query = parameters.Sort switch
        {
            "priority" => parameters.Descending ? query.OrderByDescending(p => p.Priority) : query.OrderBy(p => p.Priority),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var promotions = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = promotions.Select(p => new PromotionDto(
            p.Id, p.Code, p.Name, p.PromotionType.ToString(), p.DiscountValue, p.BuyQuantity, p.GetQuantity, p.EffectiveFrom,
            p.EffectiveTo, p.Priority, p.CustomerIds, p.CustomerCategory, p.ProductIds, p.ProductCategory, p.Status.ToString(),
            p.Version, p.PreviousVersionId, p.RuleDefinitionId, p.CreatedAt
        )).ToList();

        return new PagedResult<PromotionDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
