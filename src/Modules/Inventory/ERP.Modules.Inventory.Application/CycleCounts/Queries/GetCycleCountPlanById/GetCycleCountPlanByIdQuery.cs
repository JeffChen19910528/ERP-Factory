using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using ERP.Modules.Inventory.Application.CycleCounts.Mapping;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Queries.GetCycleCountPlanById;

public sealed record GetCycleCountPlanByIdQuery(Guid CycleCountPlanId) : IQuery<CycleCountPlanDto>;

public sealed class GetCycleCountPlanByIdQueryHandler(ICycleCountPlanRepository planRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCycleCountPlanByIdQuery, CycleCountPlanDto>
{
    public async Task<CycleCountPlanDto> Handle(GetCycleCountPlanByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);

        return plan.ToDto();
    }
}
