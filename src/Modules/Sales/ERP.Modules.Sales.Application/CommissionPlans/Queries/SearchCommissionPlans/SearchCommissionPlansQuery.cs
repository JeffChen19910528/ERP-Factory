using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.CommissionPlans.Queries.SearchCommissionPlans;

public sealed record SearchCommissionPlansQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, string? Code, Guid? SalespersonId) : IQuery<PagedResult<CommissionPlanDto>>;

public interface ICommissionPlanSearchReadStore
{
    Task<PagedResult<CommissionPlanDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, string? code, Guid? salespersonId,
        CancellationToken cancellationToken = default);
}

public sealed class SearchCommissionPlansQueryHandler(ICommissionPlanSearchReadStore readStore)
    : IRequestHandler<SearchCommissionPlansQuery, PagedResult<CommissionPlanDto>>
{
    public Task<PagedResult<CommissionPlanDto>> Handle(SearchCommissionPlansQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, request.Code, request.SalespersonId, cancellationToken);
}
