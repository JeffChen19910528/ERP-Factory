using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetApprovalDashboard;
using Microsoft.EntityFrameworkCore;
using SalesOrderApprovalStatus = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApprovalStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class ApprovalDashboardReadStore(SalesDbContext dbContext) : IApprovalDashboardReadStore
{
    public async Task<ApprovalDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var approvals = dbContext.SalesOrderApprovals.AsNoTracking().Where(a => a.CompanyId == companyId);

        var pendingCount = await approvals.CountAsync(a => a.Status == SalesOrderApprovalStatus.Pending, cancellationToken);
        var approvedCount = await approvals.CountAsync(a => a.Status == SalesOrderApprovalStatus.Approved, cancellationToken);
        var rejectedCount = await approvals.CountAsync(a => a.Status == SalesOrderApprovalStatus.Rejected, cancellationToken);
        var recalledCount = await approvals.CountAsync(a => a.Status == SalesOrderApprovalStatus.Recalled, cancellationToken);

        var pendingTotalAmount = await (
            from approval in dbContext.SalesOrderApprovals
            join order in dbContext.SalesOrders on approval.SalesOrderId equals order.Id
            where approval.CompanyId == companyId && approval.Status == SalesOrderApprovalStatus.Pending
            select order.TotalAmount).SumAsync(cancellationToken);

        // Average approval turnaround is computed client-side over the (typically small) set of
        // completed approvals - the "first history entry that concluded the chain" cannot be expressed
        // as a single SQL aggregate against an owned collection without a much more complex query.
        var completedApprovals = await approvals
            .Where(a => a.Status == SalesOrderApprovalStatus.Approved)
            .Select(a => new { a.CreatedAt, a.History })
            .ToListAsync(cancellationToken);

        double? averageApprovalHours = null;
        var hours = completedApprovals
            .Select(a => a.History.FirstOrDefault(h => h.NewStatus == SalesOrderApprovalStatus.Approved) is { } concludingEntry
                ? (double?)(concludingEntry.DecidedAt - a.CreatedAt).TotalHours
                : null)
            .Where(h => h is not null)
            .Select(h => h!.Value)
            .ToList();

        if (hours.Count > 0)
        {
            averageApprovalHours = hours.Average();
        }

        return new ApprovalDashboardDto(pendingCount, approvedCount, rejectedCount, recalledCount, pendingTotalAmount, averageApprovalHours);
    }
}
