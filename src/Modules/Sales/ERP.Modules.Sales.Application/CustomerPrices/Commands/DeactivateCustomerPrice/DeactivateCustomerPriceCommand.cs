using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.Application.CustomerPrices.Commands.DeactivateCustomerPrice;

public sealed record DeactivateCustomerPriceCommand(Guid CustomerPriceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CustomerPrice";
    public string Action => "Deactivate";
    public string? EntityId => CustomerPriceId.ToString();
}

public sealed class DeactivateCustomerPriceCommandValidator : AbstractValidator<DeactivateCustomerPriceCommand>
{
    public DeactivateCustomerPriceCommandValidator() => RuleFor(x => x.CustomerPriceId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition in Rule Engine, so a Deactivated
/// CustomerPrice can no longer win an evaluation - the two systems' Status must never drift apart.</summary>
public sealed class DeactivateCustomerPriceCommandHandler(
    CustomerPriceRepository customerPriceRepository,
    ICustomerPricingRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateCustomerPriceCommand>
{
    public async Task Handle(DeactivateCustomerPriceCommand request, CancellationToken cancellationToken)
    {
        var customerPrice = await customerPriceRepository.GetByIdAsync(request.CustomerPriceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerPrice", request.CustomerPriceId);

        customerPrice.Deactivate(currentUser.UserId);

        if (customerPrice.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.DeactivateAsync(ruleDefinitionId, cancellationToken);
        }

        customerPriceRepository.Update(customerPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
