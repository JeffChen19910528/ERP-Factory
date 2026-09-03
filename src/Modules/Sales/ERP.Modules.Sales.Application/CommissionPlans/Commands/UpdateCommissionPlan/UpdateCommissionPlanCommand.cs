using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.CommissionPlans.Commands.CreateCommissionPlan;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.UpdateCommissionPlan;

public sealed record UpdateCommissionPlanCommand(
    Guid CommissionPlanId,
    string Name,
    Guid? SalespersonId,
    string? SalespersonCategory,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<CommissionRateTierDto> Tiers) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Update";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class UpdateCommissionPlanCommandValidator : AbstractValidator<UpdateCommissionPlanCommand>
{
    public UpdateCommissionPlanCommandValidator()
    {
        RuleFor(x => x.CommissionPlanId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Tiers).NotEmpty();
        RuleForEach(x => x.Tiers).ChildRules(tier =>
        {
            tier.RuleFor(t => t.FromAmount).GreaterThanOrEqualTo(0);
            tier.RuleFor(t => t.RatePercentage).GreaterThan(0).LessThanOrEqualTo(100);
        });
    }
}

/// <summary>Draft-only, per CommissionPlan.Update()'s own guard - once Activated, editing requires
/// CreateNewCommissionPlanVersionCommand first, mirrors UpdatePromotionCommandHandler.</summary>
public sealed class UpdateCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateCommissionPlanCommand>
{
    public async Task Handle(UpdateCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        plan.Update(
            request.Name, request.SalespersonId, request.SalespersonCategory, request.EffectiveFrom, request.EffectiveTo,
            request.Priority, CreateCommissionPlanCommandHandler.ToTiers(request.Tiers), currentUser.UserId);

        commissionPlanRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
