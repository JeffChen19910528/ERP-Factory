using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ClosingStatus = global::ERP.Modules.Finance.Domain.Closing.ClosingStatus;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;
using PeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class PeriodClosingRepository(FinanceDbContext dbContext)
    : EfRepository<PeriodClosingAggregate, Guid>(dbContext), IPeriodClosingRepository
{
    public async override Task<PeriodClosingAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await IncludeChecklist(dbContext.PeriodClosings).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<PeriodClosingAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await IncludeChecklist(dbContext.PeriodClosings).FirstOrDefaultAsync(p => p.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> HasPendingAttemptAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.PeriodClosings.AnyAsync(
            p => p.CompanyId == companyId && p.FiscalPeriodId == fiscalPeriodId && p.Status == ClosingStatus.PendingApproval, cancellationToken);

    public async Task<bool> HasExecutedPeriodCloseForEveryPeriodAsync(
        Guid companyId, IReadOnlyCollection<Guid> fiscalPeriodIds, CancellationToken cancellationToken = default)
    {
        if (fiscalPeriodIds.Count == 0)
        {
            return true;
        }

        var executedPeriodIds = await dbContext.PeriodClosings
            .Where(p => p.CompanyId == companyId && p.ClosingType == ClosingType.PeriodClose && p.Status == ClosingStatus.Executed
                && fiscalPeriodIds.Contains(p.FiscalPeriodId))
            .Select(p => p.FiscalPeriodId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return fiscalPeriodIds.All(executedPeriodIds.Contains);
    }

    private static IQueryable<PeriodClosingAggregate> IncludeChecklist(IQueryable<PeriodClosingAggregate> query) =>
        query.Include(p => p.Checklist);
}
