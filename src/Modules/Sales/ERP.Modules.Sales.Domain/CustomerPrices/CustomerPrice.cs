using ERP.Modules.Sales.Domain.CustomerPrices.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Sales.Domain.CustomerPrices;

/// <summary>
/// Aggregate Root - the administratively-managed, human-editable record of "this Customer gets this
/// override on this Product, in this Currency, at this quantity-break tier" (a fixed replacement
/// UnitPrice, or a DiscountPercentage off whatever PriceList/quantity-break resolution would otherwise
/// produce), plus its own effective date range and Priority.
///
/// This aggregate is deliberately NOT the runtime pricing decision-maker. Per the user's explicit,
/// non-negotiable requirement ("do not hardcode business rules... use Rule Engine Foundation for
/// configurable pricing rules"), CustomerPrice never compares itself against competing overrides
/// (a customer-category-wide price, a quantity break, a competing Currency, a future Promotion) via a
/// hardcoded if/else chain. Instead: when a CustomerPrice is Activated, ActivateCustomerPriceCommandHandler
/// creates/re-activates a mirrored RuleDefinition in the Rule Engine module (Category
/// "Sales.CustomerPricing", Equals Conditions on CustomerId/ProductId/CurrencyId plus a
/// GreaterThanOrEqual Condition on Quantity vs. MinQuantity, one SetValue Action on TargetField
/// "UnitPrice" or "DiscountPercentage", Priority copied verbatim, EffectiveFrom/EffectiveTo copied
/// verbatim onto the RuleDefinition's own effective-date fields) via the Rule Engine module's own public
/// HTTP command API - never by editing Rule Engine's own Domain/Application/Infrastructure directly.
/// RuleDefinitionId is recorded here purely so Deactivate/Archive can mirror the same transition onto
/// that RuleDefinition; CustomerPrice's own repository/table remains the source of truth and audit trail
/// an administrator edits, while Rule Engine's EvaluateRulesQuery is what SalesOrderLineResolver actually
/// calls at order-line-pricing time to decide which of possibly several matching overrides/tiers/currencies
/// wins (highest priority, per RuleEvaluationEngine's own ordering) - see Sales/README.md's Customer
/// Pricing section for the full design write-up.
/// </summary>
public sealed class CustomerPrice : CompanyOwnedAggregateRoot<Guid>
{
    public Guid CustomerId { get; private set; }

    public Guid ProductId { get; private set; }

    /// <summary>The Currency this override's UnitPrice/DiscountPercentage is denominated in - validated
    /// (Exists/Active) via the same ICurrencyValidationService port CreateSalesOrder already uses, at
    /// CreateCustomerPriceCommandHandler time. SalesOrderLineResolver only ever asks Rule Engine to
    /// consider a CustomerPrice whose CurrencyId matches the Sales Order's own CurrencyId - never a
    /// hardcoded Sales-side comparison, since CurrencyId is also mirrored onto the RuleDefinition as an
    /// Equals Condition (see ActivateCustomerPriceCommandHandler).</summary>
    public Guid CurrencyId { get; private set; }

    public CustomerPricingType PricingType { get; private set; }

    public decimal? UnitPrice { get; private set; }

    public Percentage? DiscountPercentage { get; private set; }

    /// <summary>Quantity-break tier threshold, mirroring PriceListItem.MinQuantity's exact "highest
    /// threshold at or below the requested quantity wins" semantics (PriceList.GetPrice). Each tier for a
    /// given Customer/Product/Currency is a *separate* CustomerPrice record (one row per tier) rather than
    /// an owned child collection on a single aggregate - see Sales/README.md's Customer Pricing section for
    /// why: CustomerPrice is already a full aggregate root with its own Draft/Active/Inactive/Archived
    /// lifecycle and its own mirrored RuleDefinition per record, and every tier needs that same independent
    /// lifecycle (a customer's 1-9 unit price can be Activated/Deactivated/Archived on its own schedule,
    /// separately from their 10-49 unit price) - collapsing tiers into child rows of one aggregate would
    /// force them to share a single Status/RuleDefinitionId, which is not how PriceListItem's own tiers
    /// behave either (PriceListItem is a plain price differentiator, not a lifecycle-bearing rule mirror).
    /// The tier that wins at order time is, as with Currency and CustomerId/ProductId, decided by Rule
    /// Engine's own evaluation (a GreaterThanOrEqual Condition on MinQuantity mirrored onto the
    /// RuleDefinition), never a hardcoded Sales-side comparison.</summary>
    public int MinQuantity { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateOnly? EffectiveTo { get; private set; }

    /// <summary>Lower evaluates first, mirroring RuleDefinition.Priority verbatim (RuleEvaluationEngine
    /// orders matched rules ascending by Priority) - copied onto the mirrored RuleDefinition on Activate.</summary>
    public int Priority { get; private set; }

    public CustomerPriceStatus Status { get; private set; }

    /// <summary>Set once this record's first Activate() has created a mirrored RuleDefinition in the
    /// Rule Engine module - present for the lifetime of the record afterward so Deactivate/Archive/
    /// re-Activate can mirror the same transition onto that same RuleDefinition rather than creating
    /// duplicates.</summary>
    public Guid? RuleDefinitionId { get; private set; }

    private CustomerPrice()
    {
    }

    private CustomerPrice(
        Guid id, Guid tenantId, Guid companyId, Guid customerId, Guid productId, Guid currencyId,
        CustomerPricingType pricingType, decimal? unitPrice, decimal? discountPercentage, int minQuantity,
        DateOnly effectiveFrom, DateOnly? effectiveTo, int priority, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        CustomerId = customerId;
        ProductId = productId;
        CurrencyId = currencyId;
        PricingType = pricingType;
        UnitPrice = unitPrice;
        DiscountPercentage = discountPercentage is { } value ? Percentage.Create(value) : null;
        MinQuantity = minQuantity;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;
        Status = CustomerPriceStatus.Draft;
        MarkCreated(createdBy);
    }

    public static CustomerPrice Create(
        Guid tenantId, Guid companyId, Guid customerId, Guid productId, Guid currencyId, CustomerPricingType pricingType,
        decimal? unitPrice, decimal? discountPercentage, int minQuantity, DateOnly effectiveFrom, DateOnly? effectiveTo,
        int priority, Guid createdBy)
    {
        ValidateCurrency(currencyId);
        ValidateOverride(pricingType, unitPrice, discountPercentage);
        ValidateMinQuantity(minQuantity);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);

        var customerPrice = new CustomerPrice(
            Guid.NewGuid(), tenantId, companyId, customerId, productId, currencyId, pricingType, unitPrice,
            discountPercentage, minQuantity, effectiveFrom, effectiveTo, priority, createdBy);

        customerPrice.RaiseDomainEvent(new CustomerPriceCreated(customerPrice.Id, tenantId, companyId, customerId, productId));
        return customerPrice;
    }

    public void Update(
        CustomerPricingType pricingType, decimal? unitPrice, decimal? discountPercentage, int minQuantity,
        DateOnly effectiveFrom, DateOnly? effectiveTo, int priority, Guid actorId)
    {
        EnsureDraft();
        ValidateOverride(pricingType, unitPrice, discountPercentage);
        ValidateMinQuantity(minQuantity);
        ValidateEffectiveRange(effectiveFrom, effectiveTo);
        ValidatePriority(priority);

        PricingType = pricingType;
        UnitPrice = unitPrice;
        DiscountPercentage = discountPercentage is { } value ? Percentage.Create(value) : null;
        MinQuantity = minQuantity;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Priority = priority;

        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerPriceUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (CustomerPriceStatus.Draft or CustomerPriceStatus.Inactive))
        {
            throw new BusinessRuleViolationException("CUSTOMER_PRICE_INVALID_TRANSITION", "Only a Draft or Inactive customer price can become Active.");
        }

        Status = CustomerPriceStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerPriceActivated(Id, CustomerId, ProductId, Priority));
    }

    /// <summary>Called by ActivateCustomerPriceCommandHandler once the Rule Engine module has confirmed
    /// the mirrored RuleDefinition exists and is Active - never called from anywhere else, and never
    /// invented locally (RuleDefinitionId always originates from Rule Engine's own Create response).</summary>
    public void AttachRuleDefinition(Guid ruleDefinitionId, Guid actorId)
    {
        if (Status != CustomerPriceStatus.Active)
        {
            throw new BusinessRuleViolationException("CUSTOMER_PRICE_INVALID_TRANSITION", "A rule definition can only be attached to an Active customer price.");
        }

        RuleDefinitionId = ruleDefinitionId;
        MarkUpdated(actorId);
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CustomerPriceStatus.Active)
        {
            throw new BusinessRuleViolationException("CUSTOMER_PRICE_INVALID_TRANSITION", "Only an Active customer price can become Inactive.");
        }

        Status = CustomerPriceStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerPriceDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != CustomerPriceStatus.Inactive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_PRICE_INVALID_TRANSITION", "Only an Inactive customer price can be archived.");
        }

        Status = CustomerPriceStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new CustomerPriceArchived(Id));
    }

    public bool IsUsable(DateOnly asOf) =>
        Status == CustomerPriceStatus.Active && EffectiveFrom <= asOf && (EffectiveTo == null || EffectiveTo >= asOf);

    private void EnsureDraft()
    {
        if (Status != CustomerPriceStatus.Draft)
        {
            throw new BusinessRuleViolationException("CUSTOMER_PRICE_NOT_DRAFT", "Only a Draft customer price can be edited.");
        }
    }

    private static void ValidateOverride(CustomerPricingType pricingType, decimal? unitPrice, decimal? discountPercentage)
    {
        if (pricingType == CustomerPricingType.FixedPrice)
        {
            if (unitPrice is not { } price || price < 0)
            {
                throw new DomainException("CUSTOMER_PRICE_UNIT_PRICE_REQUIRED", "A non-negative UnitPrice is required for a FixedPrice customer price.");
            }

            if (discountPercentage is not null)
            {
                throw new DomainException("CUSTOMER_PRICE_DISCOUNT_NOT_ALLOWED", "A FixedPrice customer price cannot also specify a DiscountPercentage.");
            }
        }
        else
        {
            if (discountPercentage is null)
            {
                throw new DomainException("CUSTOMER_PRICE_DISCOUNT_REQUIRED", "A DiscountPercentage is required for a DiscountPercentage customer price.");
            }

            if (unitPrice is not null)
            {
                throw new DomainException("CUSTOMER_PRICE_UNIT_PRICE_NOT_ALLOWED", "A DiscountPercentage customer price cannot also specify a fixed UnitPrice.");
            }
        }
    }

    private static void ValidateCurrency(Guid currencyId)
    {
        if (currencyId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_PRICE_CURRENCY_REQUIRED", "A Currency is required for a customer price.");
        }
    }

    /// <summary>Mirrors PriceListItem/PriceList.AddItem's own "cannot be negative" rule verbatim - 0 (the
    /// default) means "applies from the first unit", exactly like PriceListItem's own MinQuantity.</summary>
    private static void ValidateMinQuantity(int minQuantity)
    {
        if (minQuantity < 0)
        {
            throw new DomainException("CUSTOMER_PRICE_MIN_QUANTITY_INVALID", "Minimum quantity cannot be negative.");
        }
    }

    private static void ValidateEffectiveRange(DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveTo is { } to && to < effectiveFrom)
        {
            throw new DomainException("CUSTOMER_PRICE_EFFECTIVE_RANGE_INVALID", "Effective-to date cannot be before effective-from date.");
        }
    }

    private static void ValidatePriority(int priority)
    {
        if (priority < 0)
        {
            throw new DomainException("CUSTOMER_PRICE_PRIORITY_INVALID", "Priority cannot be negative.");
        }
    }
}
