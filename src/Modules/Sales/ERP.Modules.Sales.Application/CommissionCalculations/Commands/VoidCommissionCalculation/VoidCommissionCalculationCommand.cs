using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Commands.VoidCommissionCalculation;

public sealed record VoidCommissionCalculationCommand(Guid CommissionCalculationId, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionCalculation";
    public string Action => "Void";
    public string? EntityId => CommissionCalculationId.ToString();
}

public sealed class VoidCommissionCalculationCommandValidator : AbstractValidator<VoidCommissionCalculationCommand>
{
    public VoidCommissionCalculationCommandValidator()
    {
        RuleFor(x => x.CommissionCalculationId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class VoidCommissionCalculationCommandHandler(
    CommissionCalculationRepository commissionCalculationRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<VoidCommissionCalculationCommand>
{
    public async Task Handle(VoidCommissionCalculationCommand request, CancellationToken cancellationToken)
    {
        var calculation = await commissionCalculationRepository.GetByIdAsync(request.CommissionCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionCalculation", request.CommissionCalculationId);

        calculation.Void(request.Reason, currentUser.UserId);

        commissionCalculationRepository.Update(calculation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
