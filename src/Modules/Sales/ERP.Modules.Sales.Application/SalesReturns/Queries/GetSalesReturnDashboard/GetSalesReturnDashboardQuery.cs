using ERP.BuildingBlocks.Application.Queries;
using MediatR;

namespace ERP.Modules.Sales.Application.SalesReturns.Queries.GetSalesReturnDashboard;

/// <summary>Backs the "Return Dashboard" function named in FUNCTIONS.md's Sales Return feature.</summary>
public sealed record GetSalesReturnDashboardQuery(Guid CompanyId) : IQuery<SalesReturnDashboardDto>;

public sealed record SalesReturnDashboardDto(
    int PendingApprovalCount,
    int ApprovedCount,
    int RejectedCount,
    int CancelledCount,
    decimal PendingApprovalTotalAmount,
    decimal ApprovedTotalAmount);

public interface ISalesReturnDashboardReadStore
{
    Task<SalesReturnDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public sealed class GetSalesReturnDashboardQueryHandler(ISalesReturnDashboardReadStore readStore)
    : IRequestHandler<GetSalesReturnDashboardQuery, SalesReturnDashboardDto>
{
    public Task<SalesReturnDashboardDto> Handle(GetSalesReturnDashboardQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request.CompanyId, cancellationToken);
}
