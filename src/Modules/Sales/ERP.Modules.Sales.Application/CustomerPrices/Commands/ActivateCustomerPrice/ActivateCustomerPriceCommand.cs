using System.Globalization;
using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.CustomerPrices.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;

namespace ERP.Modules.Sales.Application.CustomerPrices.Commands.ActivateCustomerPrice;

public sealed record ActivateCustomerPriceCommand(Guid CustomerPriceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CustomerPrice";
    public string Action => "Activate";
    public string? EntityId => CustomerPriceId.ToString();
}

public sealed class ActivateCustomerPriceCommandValidator : AbstractValidator<ActivateCustomerPriceCommand>
{
    public ActivateCustomerPriceCommandValidator() => RuleFor(x => x.CustomerPriceId).NotEmpty();
}

/// <summary>
/// The heart of this feature's Rule Engine integration. Activating a CustomerPrice does two things in
/// one unit of work:
///   1. The domain transition itself (Draft/Inactive -&gt; Active).
///   2. Makes Rule Engine hold a live, evaluable mirror of this override: on first Activation, creates
///      a new RuleDefinition (Category "Sales.CustomerPricing", Equals Conditions on CustomerId/ProductId/
///      CurrencyId plus a GreaterThanOrEqual Condition on Quantity vs. MinQuantity, one SetValue Action on
///      TargetField "UnitPrice" or "DiscountPercentage", Priority and EffectiveFrom/EffectiveTo copied
///      verbatim) via Rule Engine's own public HTTP command API and immediately activates it; on a
///      *re*-activation (this record was Deactivated before), simply re-activates the same,
///      already-created RuleDefinition instead of creating a duplicate.
///
/// This is a deliberate two-system design, not duplication: CustomerPrice remains the human-editable
/// record an administrator creates/edits/audits; RuleDefinition is the runtime artifact
/// DefaultCustomerPricingResolver actually asks Rule Engine to evaluate when a Sales Order line is priced,
/// so the winner-among-competing-overrides decision is never a hardcoded comparison in Sales' own code.
/// See Sales/README.md's Customer Pricing section for the full write-up, including why this was chosen
/// over the "Sales asks Rule Engine to pick among CustomerPrice candidates directly" fallback the design
/// review also allowed (Rule Engine's Create endpoint accepting inline Conditions/Actions made the
/// recommended per-record-mirrored-RuleDefinition design cleanly achievable, so the fallback was not needed).
/// </summary>
public sealed class ActivateCustomerPriceCommandHandler(
    CustomerPriceRepository customerPriceRepository,
    ICustomerPricingRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateCustomerPriceCommand>
{
    public async Task Handle(ActivateCustomerPriceCommand request, CancellationToken cancellationToken)
    {
        var customerPrice = await customerPriceRepository.GetByIdAsync(request.CustomerPriceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerPrice", request.CustomerPriceId);

        var isFirstActivation = customerPrice.RuleDefinitionId is null;

        customerPrice.Activate(currentUser.UserId);

        if (isFirstActivation)
        {
            var targetField = customerPrice.PricingType == CustomerPricingType.FixedPrice ? "UnitPrice" : "DiscountPercentage";
            var actionValue = customerPrice.PricingType == CustomerPricingType.FixedPrice
                ? customerPrice.UnitPrice!.Value.ToString(CultureInfo.InvariantCulture)
                : customerPrice.DiscountPercentage!.Value.ToString(CultureInfo.InvariantCulture);

            var ruleDefinitionId = await ruleEngineService.CreateAndActivateRuleAsync(
                code: $"SALES_CUSTOMER_PRICE_{customerPrice.Id:N}",
                name: $"Customer Pricing Override {customerPrice.CustomerId:N}/{customerPrice.ProductId:N}",
                category: DefaultCustomerPricingResolver.Category,
                priority: customerPrice.Priority,
                effectiveFrom: customerPrice.EffectiveFrom,
                effectiveTo: customerPrice.EffectiveTo,
                conditions:
                [
                    new CustomerPricingRuleCondition("CustomerId", CustomerPricingRuleOperator.Equals, customerPrice.CustomerId.ToString()),
                    new CustomerPricingRuleCondition("ProductId", CustomerPricingRuleOperator.Equals, customerPrice.ProductId.ToString()),
                    new CustomerPricingRuleCondition("CurrencyId", CustomerPricingRuleOperator.Equals, customerPrice.CurrencyId.ToString()),
                    new CustomerPricingRuleCondition(
                        "Quantity", CustomerPricingRuleOperator.GreaterThanOrEqual, customerPrice.MinQuantity.ToString(CultureInfo.InvariantCulture))
                ],
                actionType: "SetValue",
                targetField: targetField,
                actionValue: actionValue,
                cancellationToken: cancellationToken);

            customerPrice.AttachRuleDefinition(ruleDefinitionId, currentUser.UserId);
        }
        else
        {
            await ruleEngineService.ActivateAsync(customerPrice.RuleDefinitionId!.Value, cancellationToken);
        }

        customerPriceRepository.Update(customerPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
