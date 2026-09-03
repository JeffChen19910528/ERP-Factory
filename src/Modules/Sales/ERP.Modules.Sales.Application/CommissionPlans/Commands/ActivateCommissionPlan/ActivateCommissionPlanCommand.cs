using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.CommissionPlans.Services;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanEntity = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.ActivateCommissionPlan;

public sealed record ActivateCommissionPlanCommand(Guid CommissionPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Activate";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class ActivateCommissionPlanCommandValidator : AbstractValidator<ActivateCommissionPlanCommand>
{
    public ActivateCommissionPlanCommandValidator() => RuleFor(x => x.CommissionPlanId).NotEmpty();
}

/// <summary>
/// The heart of this feature's Rule Engine integration - mirrors ActivatePromotionCommandHandler's
/// two-part shape (the domain transition, plus mirroring it onto a RuleDefinition) exactly, including
/// the three activation paths: (1) Version 1 of a brand-new Code - create-and-activate a brand-new
/// RuleDefinition; (2) Version &gt; 1 of an existing Code (PreviousVersionId set) - call Rule Engine's
/// own CreateNewVersion against the prior version's RuleDefinitionId, Update it, then Activate it; (3) a
/// record being re-activated after a plain Deactivate (RuleDefinitionId already attached) simply
/// re-activates that same RuleDefinition. See CommissionPlan.cs's own doc comment for how the tiers
/// become multiple RuleActions instead of Promotion's single opaque action.
/// </summary>
public sealed class ActivateCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    ICommissionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateCommissionPlanCommand>
{
    public async Task Handle(ActivateCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        var isFirstActivation = plan.RuleDefinitionId is null;

        plan.Activate(currentUser.UserId);

        if (isFirstActivation)
        {
            var conditions = BuildConditions(plan);
            var actions = BuildActions(plan);

            Guid ruleDefinitionId;
            if (plan.PreviousVersionId is { } previousVersionId)
            {
                var previousVersion = await commissionPlanRepository.GetByIdAsync(previousVersionId, cancellationToken)
                    ?? throw new EntityNotFoundException("CommissionPlan", previousVersionId);

                if (previousVersion.RuleDefinitionId is not { } previousRuleDefinitionId)
                {
                    throw new BusinessRuleViolationException(
                        "COMMISSION_PLAN_PREVIOUS_VERSION_NOT_LINKED", "The previous version of this commission plan was never activated in Rule Engine.");
                }

                ruleDefinitionId = await ruleEngineService.CreateNewVersionAsync(previousRuleDefinitionId, cancellationToken);
                await ruleEngineService.UpdateAsync(
                    ruleDefinitionId, plan.Name, DefaultCommissionResolver.Category, plan.Priority,
                    plan.EffectiveFrom, plan.EffectiveTo, conditions, actions, cancellationToken);
                await ruleEngineService.ActivateAsync(ruleDefinitionId, cancellationToken);
            }
            else
            {
                ruleDefinitionId = await ruleEngineService.CreateAndActivateRuleAsync(
                    code: $"SALES_COMMISSION_{plan.Code}",
                    name: plan.Name,
                    category: DefaultCommissionResolver.Category,
                    priority: plan.Priority,
                    effectiveFrom: plan.EffectiveFrom,
                    effectiveTo: plan.EffectiveTo,
                    conditions: conditions,
                    actions: actions,
                    cancellationToken: cancellationToken);
            }

            plan.AttachRuleDefinition(ruleDefinitionId, currentUser.UserId);
        }
        else
        {
            await ruleEngineService.ActivateAsync(plan.RuleDefinitionId!.Value, cancellationToken);
        }

        commissionPlanRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Builds the eligibility Condition(s) for this Plan's mirrored RuleDefinition. At least one
    /// Condition is always required (RuleDefinition.Activate's own invariant): when no Salesperson/
    /// SalespersonCategory scoping was configured at all, a structurally-always-true guard
    /// (SalespersonId NotEquals the empty Guid) stands in for "applies to every Salesperson" - mirrors
    /// ActivatePromotionCommandHandler.BuildConditions exactly.</summary>
    private static IReadOnlyCollection<CommissionRuleCondition> BuildConditions(CommissionPlanEntity plan)
    {
        if (plan.SalespersonId is { } salespersonId)
        {
            return [new CommissionRuleCondition("SalespersonId", CommissionRuleOperator.Equals, salespersonId.ToString())];
        }

        if (!string.IsNullOrWhiteSpace(plan.SalespersonCategory))
        {
            return [new CommissionRuleCondition("SalespersonCategory", CommissionRuleOperator.Equals, plan.SalespersonCategory)];
        }

        return [new CommissionRuleCondition("SalespersonId", CommissionRuleOperator.NotEquals, Guid.Empty.ToString())];
    }

    /// <summary>One RuleAction per tier - see CommissionPlan.cs's own doc comment for the TargetField
    /// encoding ("Commission:{Code}:Tier{n}") that lets DefaultCommissionResolver later regroup a winning
    /// Plan's own tiers back out of Rule Engine's merged evaluation result.</summary>
    private static IReadOnlyCollection<CommissionRuleActionInput> BuildActions(CommissionPlanEntity plan) =>
        plan.Tiers
            .Select((tier, index) => new CommissionRuleActionInput("CommissionTier", $"Commission:{plan.Code}:Tier{index}", tier.Encode()))
            .ToArray();
}
