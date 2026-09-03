using Microsoft.EntityFrameworkCore;
using PromotionEntity = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionStatus = global::ERP.Modules.Sales.Domain.Promotions.PromotionStatus;
using IPromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class PromotionRepository(SalesDbContext dbContext) : EfRepository<PromotionEntity, Guid>(dbContext), IPromotionRepository
{
    public async Task<IReadOnlyList<PromotionEntity>> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await dbContext.Promotions
            .Where(p => p.TenantId == tenantId && p.Code == normalizedCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PromotionEntity>> GetActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Promotions
            .Where(p => p.CompanyId == companyId && p.Status == PromotionStatus.Active && p.RuleDefinitionId != null)
            .ToListAsync(cancellationToken);

}
