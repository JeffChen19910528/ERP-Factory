using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.Application.CustomerPrices.Commands.ArchiveCustomerPrice;

public sealed record ArchiveCustomerPriceCommand(Guid CustomerPriceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CustomerPrice";
    public string Action => "Archive";
    public string? EntityId => CustomerPriceId.ToString();
}

public sealed class ArchiveCustomerPriceCommandValidator : AbstractValidator<ArchiveCustomerPriceCommand>
{
    public ArchiveCustomerPriceCommandValidator() => RuleFor(x => x.CustomerPriceId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition in Rule Engine (Archive is a
/// soft delete on both sides) - see DeactivateCustomerPriceCommandHandler's own doc comment.</summary>
public sealed class ArchiveCustomerPriceCommandHandler(
    CustomerPriceRepository customerPriceRepository,
    ICustomerPricingRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveCustomerPriceCommand>
{
    public async Task Handle(ArchiveCustomerPriceCommand request, CancellationToken cancellationToken)
    {
        var customerPrice = await customerPriceRepository.GetByIdAsync(request.CustomerPriceId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerPrice", request.CustomerPriceId);

        customerPrice.Archive(currentUser.UserId);

        if (customerPrice.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.ArchiveAsync(ruleDefinitionId, cancellationToken);
        }

        customerPriceRepository.Update(customerPrice);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
