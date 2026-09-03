using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.CreateNewCommissionPlanVersion;

/// <summary>The Sales-side entry point for "I want to edit this Active/Inactive CommissionPlan":
/// produces a new Draft CommissionPlan (same Code, Version + 1) an administrator can then Update() and
/// Activate() - mirrors CreateNewPromotionVersionCommand exactly.</summary>
public sealed record CreateNewCommissionPlanVersionCommand(Guid CommissionPlanId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "CreateNewVersion";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class CreateNewCommissionPlanVersionCommandValidator : AbstractValidator<CreateNewCommissionPlanVersionCommand>
{
    public CreateNewCommissionPlanVersionCommandValidator() => RuleFor(x => x.CommissionPlanId).NotEmpty();
}

public sealed class CreateNewCommissionPlanVersionCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateNewCommissionPlanVersionCommand, Guid>
{
    public async Task<Guid> Handle(CreateNewCommissionPlanVersionCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        var newVersion = plan.CreateNewVersion(currentUser.UserId);

        commissionPlanRepository.Update(plan);
        commissionPlanRepository.Add(newVersion);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newVersion.Id;
    }
}
