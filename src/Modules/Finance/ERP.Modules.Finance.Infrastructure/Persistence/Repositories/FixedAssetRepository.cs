using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class FixedAssetRepository(FinanceDbContext dbContext) : EfRepository<FixedAssetAggregate, Guid>(dbContext), IFixedAssetRepository
{
    public async override Task<FixedAssetAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await IncludeHistory(dbContext.FixedAssets).FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<FixedAssetAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await IncludeHistory(dbContext.FixedAssets).FirstOrDefaultAsync(a => a.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string assetNumber, Guid? excludeAssetId = null, CancellationToken cancellationToken = default) =>
        await dbContext.FixedAssets.AnyAsync(
            a => a.CompanyId == companyId && a.AssetNumber == assetNumber && (excludeAssetId == null || a.Id != excludeAssetId),
            cancellationToken);

    public async Task<int> CountPendingTransactionsByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.FixedAssets.CountAsync(
            a => a.CompanyId == companyId && a.WorkflowInstanceId != null && a.PendingFiscalPeriodId == fiscalPeriodId, cancellationToken);

    private static IQueryable<FixedAssetAggregate> IncludeHistory(IQueryable<FixedAssetAggregate> query) =>
        query.Include(a => a.TransferHistory).Include(a => a.ValuationHistory).Include(a => a.StatusHistory);
}
