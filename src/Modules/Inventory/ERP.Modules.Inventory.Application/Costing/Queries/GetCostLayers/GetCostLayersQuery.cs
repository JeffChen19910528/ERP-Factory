using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Mapping;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using MediatR;
using ICostLayerRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostLayerRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.GetCostLayers;

/// <summary>Cost Layer inquiry - only meaningful for Fifo (empty for Average/Standard, which never persist
/// layers).</summary>
public sealed record GetCostLayersQuery(Guid ProductId, Guid WarehouseId) : IQuery<IReadOnlyCollection<CostLayerDto>>;

public sealed class GetCostLayersQueryHandler(ICostLayerRepository costLayerRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCostLayersQuery, IReadOnlyCollection<CostLayerDto>>
{
    public async Task<IReadOnlyCollection<CostLayerDto>> Handle(GetCostLayersQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var layers = await costLayerRepository.GetByProductWarehouseAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken);

        return layers.Select(l => l.ToDto()).ToList();
    }
}
