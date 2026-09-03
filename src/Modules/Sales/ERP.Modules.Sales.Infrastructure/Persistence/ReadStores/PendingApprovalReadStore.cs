using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.SearchPendingApprovals;
using Microsoft.EntityFrameworkCore;
using SalesOrderApprovalStatus = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApprovalStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class PendingApprovalReadStore(SalesDbContext dbContext) : IPendingApprovalReadStore
{
    public async Task<PagedResult<PendingApprovalSummaryDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query =
            from approval in dbContext.SalesOrderApprovals
            join order in dbContext.SalesOrders on approval.SalesOrderId equals order.Id
            where approval.CompanyId == companyId && approval.Status == SalesOrderApprovalStatus.Pending
            select new { approval, order };

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(x => x.order.Code.Contains(keyword));
        }

        query = query.OrderByDescending(x => x.approval.CreatedAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var rows = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => new PendingApprovalSummaryDto(
            x.approval.Id,
            x.order.Id,
            x.order.Code,
            x.order.TotalAmount,
            x.approval.CurrentLevel,
            x.approval.Steps.Where(s => s.Level == x.approval.CurrentLevel).Select(s => s.ApproverRole).ToArray(),
            x.approval.CreatedAt
        )).ToList();

        return new PagedResult<PendingApprovalSummaryDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
