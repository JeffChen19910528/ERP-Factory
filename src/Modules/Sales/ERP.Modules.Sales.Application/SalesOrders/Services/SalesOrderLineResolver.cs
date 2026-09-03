using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.CustomerPrices.Services;
using ERP.Modules.Sales.Application.Promotions.Services;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.SharedKernel.Exceptions;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.Application.SalesOrders.Services;

/// <summary>
/// Shared per-line resolution logic (Product validation, SalesPricingService's PriceList lookup,
/// Customer Pricing's Rule-Engine-backed override, Promotion's Rule-Engine-backed discount/free-goods
/// effect, DiscountPolicyEvaluator's ceiling check, TaxCalculationService's rate lookup) used by both
/// CreateSalesOrderCommandHandler and AddSalesOrderLineCommandHandler so the two commands cannot drift
/// apart on what "adding a line" means.
/// </summary>
public sealed class SalesOrderLineResolver(
    IProductValidationService productValidationService,
    IPriceListService priceListService,
    ICustomerPricingResolver customerPricingResolver,
    IPromotionResolver promotionResolver,
    ITaxProfileService taxProfileService,
    IDiscountPolicyEvaluator discountPolicyEvaluator)
{
    public async Task AddResolvedLineAsync(
        SalesOrderAggregate order, SalesOrderLineInput line, string? customerCategory, Guid actorId, CancellationToken cancellationToken)
    {
        var product = await productValidationService.GetAsync(line.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", $"Product '{line.ProductId}' does not exist.");
        }

        if (!product.IsActive)
        {
            throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", $"Product '{line.ProductId}' must be Active.");
        }

        if (!product.IsSaleable)
        {
            throw new BusinessRuleViolationException("PRODUCT_NOT_SALEABLE", $"Product '{line.ProductId}' must be Saleable.");
        }

        decimal unitPrice;
        if (line.UnitPrice is { } explicitPrice)
        {
            unitPrice = explicitPrice;
        }
        else
        {
            if (order.PriceListId is null)
            {
                throw new DomainException(
                    "PRICE_LIST_REQUIRED", $"Product '{line.ProductId}' has no UnitPrice and the order has no PriceListId to resolve one from.");
            }

            unitPrice = await priceListService.GetPriceAsync(order.PriceListId.Value, line.ProductId, line.Quantity, cancellationToken)
                ?? throw new DomainException("PRICE_NOT_FOUND", $"No price found for Product '{line.ProductId}' at quantity {line.Quantity} in the order's price list.");
        }

        // Customer Pricing (additive, per this feature's own README section): ask Rule Engine whether a
        // Customer-specific override wins over the PriceList/manual price just resolved above. The
        // winner-selection itself is never decided here - DefaultCustomerPricingResolver only forwards
        // to Rule Engine's EvaluateRulesQuery and reports back the merged, priority-ordered action(s).
        var customerPricing = await customerPricingResolver.ResolveAsync(
            order.CustomerId, line.ProductId, line.Quantity, customerCategory, productCategory: null, order.CurrencyId,
            order.OrderDate, cancellationToken);

        // Ceiling-check note (Promotion feature addition): prior to this feature, only the manually-input
        // line.DiscountPercentage was ever passed to IDiscountPolicyEvaluator.Evaluate - a Customer Pricing
        // DiscountPercentage override was applied straight to UnitPrice below and never subjected to
        // docs/rules/sales/discount.rule.md's ceilings at all. That was a genuine bypass, not an
        // intentional design choice (nothing in Customer Pricing's own code/tests asserts it is exempt).
        // Fixing it required no change to Customer Pricing itself or to IDiscountPolicyEvaluator's
        // interface - only accumulating every discount source (manual line discount, Customer Pricing,
        // and now Promotion) into one combined percentage *here*, in the shared resolver, before the
        // ceiling check runs. See Sales/README.md's Promotion section for the full write-up.
        var ceilingCheckDiscountPercentage = line.DiscountPercentage;

        if (customerPricing?.UnitPrice is { } overriddenUnitPrice)
        {
            unitPrice = overriddenUnitPrice;
        }
        else if (customerPricing?.DiscountPercentage is { } customerDiscount)
        {
            unitPrice *= 1 - customerDiscount / 100m;
            ceilingCheckDiscountPercentage += customerDiscount;
        }

        // Promotion (additive, per this feature's own README section): ask Rule Engine whether a
        // Promotion wins for this Customer/Product/Quantity combination. Percentage/FixedAmount reduce
        // UnitPrice directly; BuyXGetY is translated into an equivalent blended line-level discount
        // percentage rather than a second order line, because SalesOrder.AddLine forbids two lines for the
        // same Product and a Buy-X-Get-Y promotion's free units are always the same Product as the paid
        // units (see Promotion.cs's own doc comment).
        var promotion = await promotionResolver.ResolveAsync(
            order.CompanyId, order.CustomerId, line.ProductId, line.Quantity, customerCategory, productCategory: null,
            order.OrderDate, cancellationToken);

        // Percentage/FixedAmount bake the discount straight into UnitPrice (like Customer Pricing above),
        // so they must NOT also be folded into appliedDiscountPercentage - SalesOrderLine.LineTotal is
        // Quantity * UnitPrice * (1 - DiscountPercentage / 100), so doing both would double-discount the
        // line (a real bug found during this review: the Percentage/FixedAmount branches were adding the
        // same discount to both UnitPrice and appliedDiscountPercentage). Only the ceiling check - which
        // exists purely to bound the *effective* discount, not to change what gets stored - needs the
        // percentage. BuyXGetY is the one branch that legitimately adds to appliedDiscountPercentage,
        // because it deliberately never touches UnitPrice (see the doc comment below).
        var appliedDiscountPercentage = line.DiscountPercentage;

        if (promotion?.DiscountPercentage is { } promotionPercentage)
        {
            unitPrice *= 1 - promotionPercentage / 100m;
            ceilingCheckDiscountPercentage += promotionPercentage;
        }
        else if (promotion?.DiscountAmount is { } promotionAmount)
        {
            var unitPriceBeforePromotion = unitPrice;
            unitPrice = Math.Max(0m, unitPrice - promotionAmount);
            if (unitPriceBeforePromotion > 0)
            {
                ceilingCheckDiscountPercentage += promotionAmount / unitPriceBeforePromotion * 100m;
            }
        }
        else if (promotion is { BuyQuantity: { } buyQuantity, GetQuantity: { } getQuantity } && line.Quantity > 0)
        {
            var bundleSize = buyQuantity + getQuantity;
            var bundles = Math.Floor(line.Quantity / bundleSize);
            var freeUnits = bundles * getQuantity;
            if (freeUnits > 0)
            {
                var buyXGetYDiscountPercentage = freeUnits / line.Quantity * 100m;
                appliedDiscountPercentage += buyXGetYDiscountPercentage;
                ceilingCheckDiscountPercentage += buyXGetYDiscountPercentage;
            }
        }

        discountPolicyEvaluator.Evaluate(customerCategory, ceilingCheckDiscountPercentage, order.DocumentDiscountPercentage.Value);

        order.AddLine(line.ProductId, line.Quantity, unitPrice, appliedDiscountPercentage, line.TaxProfileId, line.LineWarehouseId, line.Remark, actorId);

        if (line.TaxProfileId is { } taxProfileId)
        {
            var taxProfile = await taxProfileService.GetAsync(taxProfileId, cancellationToken);
            if (!taxProfile.Exists)
            {
                throw new DomainException("TAX_PROFILE_NOT_FOUND", $"Tax Profile '{taxProfileId}' does not exist.");
            }

            if (!taxProfile.IsActive)
            {
                throw new BusinessRuleViolationException("TAX_PROFILE_NOT_ACTIVE", $"Tax Profile '{taxProfileId}' must be Active.");
            }

            var rate = await taxProfileService.GetRateAsOfAsync(taxProfileId, order.OrderDate, cancellationToken)
                ?? throw new DomainException("TAX_RATE_NOT_FOUND", $"No tax rate found for Tax Profile '{taxProfileId}' as of {order.OrderDate}.");

            var addedLine = order.Lines.Single(l => l.ProductId == line.ProductId);
            order.ApplyLineTax(addedLine.Id, addedLine.LineTotal * rate, actorId);
        }
    }
}
