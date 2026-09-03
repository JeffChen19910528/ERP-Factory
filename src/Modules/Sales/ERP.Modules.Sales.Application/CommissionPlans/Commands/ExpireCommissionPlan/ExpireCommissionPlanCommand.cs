using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.ExpireCommissionPlan;

public sealed record ExpireCommissionPlanCommand(Guid CommissionPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Expire";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class ExpireCommissionPlanCommandValidator : AbstractValidator<ExpireCommissionPlanCommand>
{
    public ExpireCommissionPlanCommandValidator() => RuleFor(x => x.CommissionPlanId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition (Deactivate, since Rule Engine
/// itself has no separate "Expired" concept) - mirrors ExpirePromotionCommandHandler exactly.</summary>
public sealed class ExpireCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    ICommissionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ExpireCommissionPlanCommand>
{
    public async Task Handle(ExpireCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        plan.Expire(currentUser.UserId);

        if (plan.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.DeactivateAsync(ruleDefinitionId, cancellationToken);
        }

        commissionPlanRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
