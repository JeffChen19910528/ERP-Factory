using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Mapping;
using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.GetCostingPolicyById;

public sealed record GetCostingPolicyByIdQuery(Guid CostingPolicyId) : IQuery<CostingPolicyDto>;

public sealed class GetCostingPolicyByIdQueryHandler(ICostingPolicyRepository costingPolicyRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCostingPolicyByIdQuery, CostingPolicyDto>
{
    public async Task<CostingPolicyDto> Handle(GetCostingPolicyByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByIdAsync(request.CostingPolicyId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.CostingPolicyId);

        policy.EnsureBelongsToCompany(companyId);

        return policy.ToDto();
    }
}
