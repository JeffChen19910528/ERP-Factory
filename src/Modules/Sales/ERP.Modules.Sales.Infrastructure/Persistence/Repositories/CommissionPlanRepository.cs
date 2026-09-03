using Microsoft.EntityFrameworkCore;
using CommissionPlanEntity = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using CommissionPlanStatus = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlanStatus;
using ICommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class CommissionPlanRepository(SalesDbContext dbContext) : EfRepository<CommissionPlanEntity, Guid>(dbContext), ICommissionPlanRepository
{
    public async Task<IReadOnlyList<CommissionPlanEntity>> GetByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        return await dbContext.CommissionPlans
            .Where(p => p.TenantId == tenantId && p.Code == normalizedCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CommissionPlanEntity>> GetActiveByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.CommissionPlans
            .Where(p => p.CompanyId == companyId && p.Status == CommissionPlanStatus.Active && p.RuleDefinitionId != null)
            .ToListAsync(cancellationToken);

}
