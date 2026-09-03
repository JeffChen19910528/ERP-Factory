using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ClosingStatus = global::ERP.Modules.Finance.Domain.Closing.ClosingStatus;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;
using YearEndClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class YearEndClosingRepository(FinanceDbContext dbContext)
    : EfRepository<YearEndClosingAggregate, Guid>(dbContext), IYearEndClosingRepository
{
    public async Task<YearEndClosingAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.YearEndClosings.FirstOrDefaultAsync(y => y.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> HasPendingAttemptAsync(Guid companyId, Guid fiscalYearId, CancellationToken cancellationToken = default) =>
        await dbContext.YearEndClosings.AnyAsync(
            y => y.CompanyId == companyId && y.FiscalYearId == fiscalYearId && y.Status == ClosingStatus.PendingApproval, cancellationToken);
}
