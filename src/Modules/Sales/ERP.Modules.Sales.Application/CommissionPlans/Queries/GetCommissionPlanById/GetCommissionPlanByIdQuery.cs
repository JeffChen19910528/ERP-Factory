using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using ERP.Modules.Sales.Application.CommissionPlans.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Queries.GetCommissionPlanById;

public sealed record GetCommissionPlanByIdQuery(Guid CommissionPlanId) : IQuery<CommissionPlanDto>;

public sealed class GetCommissionPlanByIdQueryHandler(CommissionPlanRepository commissionPlanRepository)
    : IRequestHandler<GetCommissionPlanByIdQuery, CommissionPlanDto>
{
    public async Task<CommissionPlanDto> Handle(GetCommissionPlanByIdQuery request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        return plan.ToDto();
    }
}
