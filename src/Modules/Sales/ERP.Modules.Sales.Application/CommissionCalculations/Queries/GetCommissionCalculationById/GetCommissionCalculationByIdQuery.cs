using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.CommissionCalculations.Dtos;
using ERP.Modules.Sales.Application.CommissionCalculations.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Queries.GetCommissionCalculationById;

public sealed record GetCommissionCalculationByIdQuery(Guid CommissionCalculationId) : IQuery<CommissionCalculationDto>;

public sealed class GetCommissionCalculationByIdQueryHandler(CommissionCalculationRepository commissionCalculationRepository)
    : IRequestHandler<GetCommissionCalculationByIdQuery, CommissionCalculationDto>
{
    public async Task<CommissionCalculationDto> Handle(GetCommissionCalculationByIdQuery request, CancellationToken cancellationToken)
    {
        var calculation = await commissionCalculationRepository.GetByIdAsync(request.CommissionCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionCalculation", request.CommissionCalculationId);

        return calculation.ToDto();
    }
}
