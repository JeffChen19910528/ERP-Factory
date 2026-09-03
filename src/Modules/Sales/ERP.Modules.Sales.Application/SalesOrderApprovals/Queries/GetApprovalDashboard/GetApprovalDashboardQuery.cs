using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Queries.GetApprovalDashboard;

/// <summary>Backs the Dashboard requirement (Pending Approval / Rejected Orders / Approval Statistics /
/// Workflow Statistics).</summary>
public sealed record GetApprovalDashboardQuery(Guid CompanyId) : IQuery<ApprovalDashboardDto>;

public interface IApprovalDashboardReadStore
{
    Task<ApprovalDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public sealed class GetApprovalDashboardQueryHandler(IApprovalDashboardReadStore readStore)
    : IRequestHandler<GetApprovalDashboardQuery, ApprovalDashboardDto>
{
    public Task<ApprovalDashboardDto> Handle(GetApprovalDashboardQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request.CompanyId, cancellationToken);
}
