using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionCalculations.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Queries.SearchCommissionCalculations;

public sealed record SearchCommissionCalculationsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, string? Status, Guid? SalespersonId, Guid? SalesOrderId)
    : IQuery<PagedResult<CommissionCalculationDto>>;

public interface ICommissionCalculationSearchReadStore
{
    Task<PagedResult<CommissionCalculationDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, Guid? salespersonId, Guid? salesOrderId,
        CancellationToken cancellationToken = default);
}

public sealed class SearchCommissionCalculationsQueryHandler(ICommissionCalculationSearchReadStore readStore)
    : IRequestHandler<SearchCommissionCalculationsQuery, PagedResult<CommissionCalculationDto>>
{
    public Task<PagedResult<CommissionCalculationDto>> Handle(SearchCommissionCalculationsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, request.SalespersonId, request.SalesOrderId, cancellationToken);
}
