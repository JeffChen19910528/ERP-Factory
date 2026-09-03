using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;
using RevaluationRunStatus = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRunStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class RevaluationRunRepository(FinanceDbContext dbContext)
    : EfRepository<RevaluationRunAggregate, Guid>(dbContext), IRevaluationRunRepository
{
    public async override Task<RevaluationRunAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await IncludeResults(dbContext.RevaluationRuns).FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

    public async Task<RevaluationRunAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await IncludeResults(dbContext.RevaluationRuns).FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string runNumber, Guid? excludeRunId = null, CancellationToken cancellationToken = default) =>
        await dbContext.RevaluationRuns.AnyAsync(
            r => r.CompanyId == companyId && r.RunNumber == runNumber && (excludeRunId == null || r.Id != excludeRunId), cancellationToken);

    public async Task<IReadOnlyList<string>> GetClaimedIdempotencyKeysAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.RevaluationRuns
            .Where(r => r.CompanyId == companyId)
            .SelectMany(r => r.Results)
            .Where(res => res.CompanyId == companyId && res.PostedIdempotencyKey != null)
            .Select(res => res.PostedIdempotencyKey!)
            .ToListAsync(cancellationToken);

    public async Task<decimal?> GetLastPostedRevaluationRateAsync(
        Guid companyId, Guid accountId, Guid currencyId, CancellationToken cancellationToken = default)
    {
        // Ordered client-side (SQLite, the integration-test provider, does not support ordering by
        // DateTimeOffset in SQL) - the candidate set is bounded to one Company/Account/Currency's own Posted
        // Runs, never unbounded.
        var candidates = await IncludeResults(dbContext.RevaluationRuns)
            .Where(r => r.CompanyId == companyId && r.Status == RevaluationRunStatus.Posted)
            .SelectMany(r => r.Results, (r, res) => new { Run = r, Result = res })
            .Where(x => x.Result.AccountId == accountId && x.Result.CurrencyId == currencyId && x.Result.PostedIdempotencyKey != null)
            .ToListAsync(cancellationToken);

        return candidates.OrderByDescending(x => x.Run.CreatedAt).Select(x => (decimal?)x.Result.RevaluationRate).FirstOrDefault();
    }

    public async Task<IReadOnlyList<RevaluationRunAggregate>> GetPostedByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await IncludeResults(dbContext.RevaluationRuns)
            .Where(r => r.CompanyId == companyId && r.FiscalPeriodId == fiscalPeriodId && r.Status == RevaluationRunStatus.Posted)
            .ToListAsync(cancellationToken);

    private static IQueryable<RevaluationRunAggregate> IncludeResults(IQueryable<RevaluationRunAggregate> query) => query.Include(r => r.Results);
}
