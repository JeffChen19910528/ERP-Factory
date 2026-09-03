using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Mapping;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.GetCostingPolicyByProductWarehouse;

public sealed record GetCostingPolicyByProductWarehouseQuery(Guid ProductId, Guid WarehouseId) : IQuery<CostingPolicyDto>;

public sealed class GetCostingPolicyByProductWarehouseQueryHandler(ICostingPolicyRepository costingPolicyRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCostingPolicyByProductWarehouseQuery, CostingPolicyDto>
{
    public async Task<CostingPolicyDto> Handle(GetCostingPolicyByProductWarehouseQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByProductWarehouseAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.ProductId);

        return policy.ToDto();
    }
}
