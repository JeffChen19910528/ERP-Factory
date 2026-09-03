using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using DepreciationRunAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;
using DepreciationRunStatus = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunStatus;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class DepreciationRunRepository(FinanceDbContext dbContext)
    : EfRepository<DepreciationRunAggregate, Guid>(dbContext), IDepreciationRunRepository
{
    public async override Task<DepreciationRunAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await IncludeLines(dbContext.DepreciationRuns).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<DepreciationRunAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await IncludeLines(dbContext.DepreciationRuns).FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string runNumber, Guid? excludeRunId = null, CancellationToken cancellationToken = default) =>
        await dbContext.DepreciationRuns.AnyAsync(
            r => r.CompanyId == companyId && r.RunNumber == runNumber && (excludeRunId == null || r.Id != excludeRunId), cancellationToken);

    public async Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.DepreciationRuns.CountAsync(
            r => r.CompanyId == companyId && r.FiscalPeriodId == fiscalPeriodId
                && (r.Status == DepreciationRunStatus.Draft || r.Status == DepreciationRunStatus.PendingApproval),
            cancellationToken);

    private static IQueryable<DepreciationRunAggregate> IncludeLines(IQueryable<DepreciationRunAggregate> query) => query.Include(r => r.Lines);
}
