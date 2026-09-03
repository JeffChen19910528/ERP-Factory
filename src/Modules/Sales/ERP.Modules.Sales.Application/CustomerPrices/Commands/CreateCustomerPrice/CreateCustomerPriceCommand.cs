using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerPriceAggregate = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;

namespace ERP.Modules.Sales.Application.CustomerPrices.Commands.CreateCustomerPrice;

public sealed record CreateCustomerPriceCommand(
    Guid CustomerId,
    Guid ProductId,
    Guid CurrencyId,
    CustomerPricingType PricingType,
    decimal? UnitPrice,
    decimal? DiscountPercentage,
    int MinQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CustomerPrice";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCustomerPriceCommandValidator : AbstractValidator<CreateCustomerPriceCommand>
{
    public CreateCustomerPriceCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.PricingType).IsInEnum();
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).When(x => x.UnitPrice.HasValue);
        RuleFor(x => x.DiscountPercentage).InclusiveBetween(0, 100).When(x => x.DiscountPercentage.HasValue);
    }
}

/// <summary>Validates CustomerId (Exists/Active), ProductId (Exists/Active) and CurrencyId (Exists/Active)
/// via the same HTTP validation services Sales Order already uses (ICurrencyValidationService is the
/// exact port CreateSalesOrderCommandHandler uses for its own Currency check) - CustomerPrice is not
/// usable for a Customer/Product/Currency combination that does not exist or is inactive, per this
/// feature's Preconditions.</summary>
public sealed class CreateCustomerPriceCommandHandler(
    CustomerPriceRepository customerPriceRepository,
    ICustomerValidationService customerValidationService,
    IProductValidationService productValidationService,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCustomerPriceCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerPriceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Customer Price.");

        var customer = await customerValidationService.GetAsync(request.CustomerId, cancellationToken);
        if (!customer.Exists || !customer.IsActive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID", "The Customer must exist and be Active.");
        }

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists || !product.IsActive)
        {
            throw new BusinessRuleViolationException("PRODUCT_INVALID", "The Product must exist and be Active.");
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists || !currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_INVALID", "The Currency must exist and be enabled.");
        }

        var customerPrice = CustomerPriceAggregate.Create(
            currentUser.TenantId, companyId, request.CustomerId, request.ProductId, request.CurrencyId, request.PricingType,
            request.UnitPrice, request.DiscountPercentage, request.MinQuantity, request.EffectiveFrom, request.EffectiveTo,
            request.Priority, currentUser.UserId);

        customerPriceRepository.Add(customerPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return customerPrice.Id;
    }
}
