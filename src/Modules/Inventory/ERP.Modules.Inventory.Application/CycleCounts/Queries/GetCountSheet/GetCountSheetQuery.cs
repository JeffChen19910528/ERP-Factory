using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.CycleCounts.Dtos;
using ERP.Modules.Inventory.Application.CycleCounts.Mapping;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Queries.GetCountSheet;

/// <summary>Count Sheet is a read projection of a Plan's own Tasks, not a separate persisted aggregate - see
/// docs/specifications/usecases/inventory/CycleCount.md's "Count Sheet" rule.</summary>
public sealed record GetCountSheetQuery(Guid CycleCountPlanId) : IQuery<CountSheetDto>;

public sealed class GetCountSheetQueryHandler(ICycleCountPlanRepository planRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCountSheetQuery, CountSheetDto>
{
    public async Task<CountSheetDto> Handle(GetCountSheetQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);

        return plan.ToCountSheetDto();
    }
}
