using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Commands.ApproveCommissionCalculation;

/// <summary>A direct, permission-gated status change (Sales.CommissionCalculation.Approve) rather than
/// full Workflow-module integration - see CommissionCalculation.Approve's own doc comment for why.</summary>
public sealed record ApproveCommissionCalculationCommand(Guid CommissionCalculationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionCalculation";
    public string Action => "Approve";
    public string? EntityId => CommissionCalculationId.ToString();
}

public sealed class ApproveCommissionCalculationCommandValidator : AbstractValidator<ApproveCommissionCalculationCommand>
{
    public ApproveCommissionCalculationCommandValidator() => RuleFor(x => x.CommissionCalculationId).NotEmpty();
}

public sealed class ApproveCommissionCalculationCommandHandler(
    CommissionCalculationRepository commissionCalculationRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ApproveCommissionCalculationCommand>
{
    public async Task Handle(ApproveCommissionCalculationCommand request, CancellationToken cancellationToken)
    {
        var calculation = await commissionCalculationRepository.GetByIdAsync(request.CommissionCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionCalculation", request.CommissionCalculationId);

        calculation.Approve(currentUser.UserId);

        commissionCalculationRepository.Update(calculation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
