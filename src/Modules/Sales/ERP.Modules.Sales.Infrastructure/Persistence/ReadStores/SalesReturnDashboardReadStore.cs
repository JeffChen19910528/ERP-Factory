using ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnDashboard;
using Microsoft.EntityFrameworkCore;
using SalesReturnStatus = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturnStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class SalesReturnDashboardReadStore(SalesDbContext dbContext) : ISalesReturnDashboardReadStore
{
    public async Task<SalesReturnDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.SalesReturns.AsNoTracking().Where(r => r.CompanyId == companyId);

        var pendingApprovalCount = await query.CountAsync(r => r.Status == SalesReturnStatus.Submitted, cancellationToken);
        var approvedCount = await query.CountAsync(r => r.Status == SalesReturnStatus.Approved, cancellationToken);
        var rejectedCount = await query.CountAsync(r => r.Status == SalesReturnStatus.Rejected, cancellationToken);
        var cancelledCount = await query.CountAsync(r => r.Status == SalesReturnStatus.Cancelled, cancellationToken);

        var pendingApprovalTotalAmount = await query
            .Where(r => r.Status == SalesReturnStatus.Submitted)
            .SelectMany(r => r.Lines)
            .SumAsync(l => (decimal?)l.LineTotal, cancellationToken) ?? 0m;

        var approvedTotalAmount = await query
            .Where(r => r.Status == SalesReturnStatus.Approved)
            .SelectMany(r => r.Lines)
            .SumAsync(l => (decimal?)l.LineTotal, cancellationToken) ?? 0m;

        return new SalesReturnDashboardDto(pendingApprovalCount, approvedCount, rejectedCount, cancelledCount, pendingApprovalTotalAmount, approvedTotalAmount);
    }
}
