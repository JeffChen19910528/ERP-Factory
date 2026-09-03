using Microsoft.EntityFrameworkCore;
using CommissionCalculationEntity = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;
using ICommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class CommissionCalculationRepository(SalesDbContext dbContext) : EfRepository<CommissionCalculationEntity, Guid>(dbContext), ICommissionCalculationRepository
{
    public async Task<CommissionCalculationEntity?> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default) =>
        await dbContext.CommissionCalculations.FirstOrDefaultAsync(c => c.SalesOrderId == salesOrderId, cancellationToken);

}
