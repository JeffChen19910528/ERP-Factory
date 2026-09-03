using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.CycleCounts.Queries.SearchCycleCountPlans;

public sealed record SearchCycleCountPlansQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? WarehouseId) : IQuery<PagedResult<CycleCountPlanDto>>;

public interface ICycleCountPlanSearchReadStore
{
    Task<PagedResult<CycleCountPlanDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? warehouseId, CancellationToken cancellationToken = default);
}

public sealed class SearchCycleCountPlansQueryHandler(ICycleCountPlanSearchReadStore readStore)
    : IRequestHandler<SearchCycleCountPlansQuery, PagedResult<CycleCountPlanDto>>
{
    public Task<PagedResult<CycleCountPlanDto>> Handle(SearchCycleCountPlansQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.WarehouseId, cancellationToken);
}
