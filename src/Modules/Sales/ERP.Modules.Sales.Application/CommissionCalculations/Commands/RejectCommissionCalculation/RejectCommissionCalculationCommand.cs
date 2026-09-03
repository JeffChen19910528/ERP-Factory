using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.Commands.RejectCommissionCalculation;

public sealed record RejectCommissionCalculationCommand(Guid CommissionCalculationId, string Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionCalculation";
    public string Action => "Reject";
    public string? EntityId => CommissionCalculationId.ToString();
}

public sealed class RejectCommissionCalculationCommandValidator : AbstractValidator<RejectCommissionCalculationCommand>
{
    public RejectCommissionCalculationCommandValidator()
    {
        RuleFor(x => x.CommissionCalculationId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class RejectCommissionCalculationCommandHandler(
    CommissionCalculationRepository commissionCalculationRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RejectCommissionCalculationCommand>
{
    public async Task Handle(RejectCommissionCalculationCommand request, CancellationToken cancellationToken)
    {
        var calculation = await commissionCalculationRepository.GetByIdAsync(request.CommissionCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionCalculation", request.CommissionCalculationId);

        calculation.Reject(request.Reason, currentUser.UserId);

        commissionCalculationRepository.Update(calculation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
