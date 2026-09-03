using System.Globalization;
using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Promotions.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;
using PromotionEntity = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.Application.Promotions.Commands.ActivatePromotion;

public sealed record ActivatePromotionCommand(Guid PromotionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Activate";
    public string? EntityId => PromotionId.ToString();
}

public sealed class ActivatePromotionCommandValidator : AbstractValidator<ActivatePromotionCommand>
{
    public ActivatePromotionCommandValidator() => RuleFor(x => x.PromotionId).NotEmpty();
}

/// <summary>
/// The heart of this feature's Rule Engine integration - mirrors ActivateCustomerPriceCommandHandler's
/// two-part shape (the domain transition, plus mirroring it onto a RuleDefinition) with one addition:
/// Promotion's own Version/CreateNewVersion means a Draft being activated for the first time can be
/// either (a) Version 1 of a brand-new Code - create-and-activate a brand-new RuleDefinition - or
/// (b) Version &gt; 1 of an existing Code (PreviousVersionId is set) - call Rule Engine's own
/// CreateNewVersion against the prior version's RuleDefinitionId, Update it to this version's current
/// field values, then Activate it. Case (b) is what "editing an Active Promotion goes through Rule
/// Engine's own versioning, not a second mechanism in Sales" (Promotion.cs's own doc comment) actually
/// means at runtime: Rule Engine's ActivateRuleDefinitionCommandHandler already deactivates any other
/// Active RuleDefinition sharing that Code, so the prior version stops winning evaluations automatically.
/// A record being re-activated after a plain Deactivate (RuleDefinitionId already attached) simply
/// re-activates that same RuleDefinition, exactly like CustomerPrice.
/// </summary>
public sealed class ActivatePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IPromotionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivatePromotionCommand>
{
    public async Task Handle(ActivatePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        var isFirstActivation = promotion.RuleDefinitionId is null;

        promotion.Activate(currentUser.UserId);

        if (isFirstActivation)
        {
            var (actionType, targetField, actionValue) = BuildAction(promotion);
            var conditions = BuildConditions(promotion);

            Guid ruleDefinitionId;
            if (promotion.PreviousVersionId is { } previousVersionId)
            {
                var previousVersion = await promotionRepository.GetByIdAsync(previousVersionId, cancellationToken)
                    ?? throw new EntityNotFoundException("Promotion", previousVersionId);

                if (previousVersion.RuleDefinitionId is not { } previousRuleDefinitionId)
                {
                    throw new BusinessRuleViolationException(
                        "PROMOTION_PREVIOUS_VERSION_NOT_LINKED", "The previous version of this promotion was never activated in Rule Engine.");
                }

                ruleDefinitionId = await ruleEngineService.CreateNewVersionAsync(previousRuleDefinitionId, cancellationToken);
                await ruleEngineService.UpdateAsync(
                    ruleDefinitionId, promotion.Name, DefaultPromotionResolver.Category, promotion.Priority,
                    promotion.EffectiveFrom, promotion.EffectiveTo, conditions, actionType, targetField, actionValue, cancellationToken);
                await ruleEngineService.ActivateAsync(ruleDefinitionId, cancellationToken);
            }
            else
            {
                ruleDefinitionId = await ruleEngineService.CreateAndActivateRuleAsync(
                    code: $"SALES_PROMOTION_{promotion.Code}",
                    name: promotion.Name,
                    category: DefaultPromotionResolver.Category,
                    priority: promotion.Priority,
                    effectiveFrom: promotion.EffectiveFrom,
                    effectiveTo: promotion.EffectiveTo,
                    conditions: conditions,
                    actionType: actionType,
                    targetField: targetField,
                    actionValue: actionValue,
                    cancellationToken: cancellationToken);
            }

            promotion.AttachRuleDefinition(ruleDefinitionId, currentUser.UserId);
        }
        else
        {
            await ruleEngineService.ActivateAsync(promotion.RuleDefinitionId!.Value, cancellationToken);
        }

        promotionRepository.Update(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Builds the AND-combined eligibility Conditions for this Promotion's mirrored
    /// RuleDefinition. At least one Condition is always required (RuleDefinition.Activate's own
    /// invariant): when no Customer/Product scoping was configured at all, a structurally-always-true
    /// guard (CustomerId NotEquals the empty Guid, which every real Sales Order line's Customer always
    /// satisfies) stands in for "applies to every Customer/Product" - RuleOperator has no dedicated
    /// "always true" concept, and Equals/In both require Rule Engine to have already agreed on a domain
    /// this Sales Order line context always supplies, which CustomerId already is.</summary>
    private static IReadOnlyCollection<PromotionRuleCondition> BuildConditions(PromotionEntity promotion)
    {
        var conditions = new List<PromotionRuleCondition>();

        if (promotion.ProductIds.Count > 0)
        {
            conditions.Add(new PromotionRuleCondition("ProductId", PromotionRuleOperator.In, string.Join(',', promotion.ProductIds)));
        }
        else if (!string.IsNullOrWhiteSpace(promotion.ProductCategory))
        {
            conditions.Add(new PromotionRuleCondition("ProductCategory", PromotionRuleOperator.Equals, promotion.ProductCategory));
        }

        if (promotion.CustomerIds.Count > 0)
        {
            conditions.Add(new PromotionRuleCondition("CustomerId", PromotionRuleOperator.In, string.Join(',', promotion.CustomerIds)));
        }
        else if (!string.IsNullOrWhiteSpace(promotion.CustomerCategory))
        {
            conditions.Add(new PromotionRuleCondition("CustomerCategory", PromotionRuleOperator.Equals, promotion.CustomerCategory));
        }

        if (promotion.PromotionType == PromotionType.BuyXGetY)
        {
            var bundleSize = promotion.BuyQuantity!.Value + promotion.GetQuantity!.Value;
            conditions.Add(new PromotionRuleCondition("Quantity", PromotionRuleOperator.GreaterThanOrEqual, bundleSize.ToString(CultureInfo.InvariantCulture)));
        }

        if (conditions.Count == 0)
        {
            conditions.Add(new PromotionRuleCondition("CustomerId", PromotionRuleOperator.NotEquals, Guid.Empty.ToString()));
        }

        return conditions;
    }

    private static (string ActionType, string TargetField, string Value) BuildAction(PromotionEntity promotion) => promotion.PromotionType switch
    {
        PromotionType.Percentage => ("SetValue", "DiscountPercentage", promotion.DiscountValue!.Value.ToString(CultureInfo.InvariantCulture)),
        PromotionType.FixedAmount => ("SetValue", "DiscountAmount", promotion.DiscountValue!.Value.ToString(CultureInfo.InvariantCulture)),
        PromotionType.BuyXGetY => ("BuyXGetY", "FreeGoods", $"{promotion.BuyQuantity!.Value}:{promotion.GetQuantity!.Value}"),
        _ => throw new DomainException("PROMOTION_TYPE_INVALID", "Unknown promotion type.")
    };
}
