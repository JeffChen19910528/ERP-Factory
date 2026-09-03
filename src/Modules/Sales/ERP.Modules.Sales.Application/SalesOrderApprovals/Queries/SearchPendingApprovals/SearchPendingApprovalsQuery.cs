using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.SearchPendingApprovals;

/// <summary>Backs the Approval Inbox / Pending Approval List. Visible to anyone holding
/// `Sales.Order.Approve` for the company - not filtered to "only approvals where I hold the current
/// step's role", since resolving "which roles does the current user hold" requires Identity/Permission
/// integration this feature does not add (documented gap in the module README).</summary>
public sealed record SearchPendingApprovalsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<PendingApprovalSummaryDto>>;

public interface IPendingApprovalReadStore
{
    Task<PagedResult<PendingApprovalSummaryDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchPendingApprovalsQueryHandler(IPendingApprovalReadStore readStore)
    : IRequestHandler<SearchPendingApprovalsQuery, PagedResult<PendingApprovalSummaryDto>>
{
    public Task<PagedResult<PendingApprovalSummaryDto>> Handle(SearchPendingApprovalsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
