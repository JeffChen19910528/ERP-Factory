using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;

namespace ERP.Modules.Sales.Application.CustomerPrices.Commands.UpdateCustomerPrice;

public sealed record UpdateCustomerPriceCommand(
    Guid CustomerPriceId,
    CustomerPricingType PricingType,
    decimal? UnitPrice,
    decimal? DiscountPercentage,
    int MinQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CustomerPrice";
    public string Action => "Update";
    public string? EntityId => CustomerPriceId.ToString();
}

public sealed class UpdateCustomerPriceCommandValidator : AbstractValidator<UpdateCustomerPriceCommand>
{
    public UpdateCustomerPriceCommandValidator()
    {
        RuleFor(x => x.CustomerPriceId).NotEmpty();
        RuleFor(x => x.PricingType).IsInEnum();
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0).When(x => x.UnitPrice.HasValue);
        RuleFor(x => x.DiscountPercentage).InclusiveBetween(0, 100).When(x => x.DiscountPercentage.HasValue);
    }
}

/// <summary>Draft-only, per CustomerPrice.Update()'s own guard - once Activated, the record's mirrored
/// RuleDefinition in Rule Engine is live and must be re-created (Deactivate, Archive, then a brand new
/// CustomerPrice) rather than edited in place, the same "immutable-once-Active" shape RuleDefinition
/// itself follows.</summary>
public sealed class UpdateCustomerPriceCommandHandler(
    CustomerPriceRepository customerPriceRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateCustomerPriceCommand>
{
    public async Task Handle(UpdateCustomerPriceCommand request, CancellationToken cancellationToken)
    {
        var customerPrice = await customerPriceRepository.GetByIdAsync(request.CustomerPriceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerPrice", request.CustomerPriceId);

        customerPrice.Update(
            request.PricingType, request.UnitPrice, request.DiscountPercentage, request.MinQuantity,
            request.EffectiveFrom, request.EffectiveTo, request.Priority, currentUser.UserId);

        customerPriceRepository.Update(customerPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
