using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Commands.SettleCommissionCalculation;

/// <summary>Record-keeping marker only - actual payment posting is Finance's own scope (Phase 7, does
/// not exist yet). See CommissionCalculation.Settle's own doc comment.</summary>
public sealed record SettleCommissionCalculationCommand(Guid CommissionCalculationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionCalculation";
    public string Action => "Settle";
    public string? EntityId => CommissionCalculationId.ToString();
}

public sealed class SettleCommissionCalculationCommandValidator : AbstractValidator<SettleCommissionCalculationCommand>
{
    public SettleCommissionCalculationCommandValidator() => RuleFor(x => x.CommissionCalculationId).NotEmpty();
}

public sealed class SettleCommissionCalculationCommandHandler(
    CommissionCalculationRepository commissionCalculationRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SettleCommissionCalculationCommand>
{
    public async Task Handle(SettleCommissionCalculationCommand request, CancellationToken cancellationToken)
    {
        var calculation = await commissionCalculationRepository.GetByIdAsync(request.CommissionCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionCalculation", request.CommissionCalculationId);

        calculation.Settle(currentUser.UserId);

        commissionCalculationRepository.Update(calculation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
