using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Mapping;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using MediatR;
using ICostAdjustmentRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.SearchCostAdjustments;

public sealed record SearchCostAdjustmentsQuery(Guid ProductId, Guid WarehouseId) : IQuery<IReadOnlyCollection<CostAdjustmentDto>>;

public sealed class SearchCostAdjustmentsQueryHandler(ICostAdjustmentRepository costAdjustmentRepository, ICurrentUserContext currentUser)
    : IRequestHandler<SearchCostAdjustmentsQuery, IReadOnlyCollection<CostAdjustmentDto>>
{
    public async Task<IReadOnlyCollection<CostAdjustmentDto>> Handle(SearchCostAdjustmentsQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var adjustments = await costAdjustmentRepository.SearchByProductWarehouseAsync(
            companyId, request.ProductId, request.WarehouseId, cancellationToken);

        return adjustments.Select(a => a.ToDto()).ToList();
    }
}
