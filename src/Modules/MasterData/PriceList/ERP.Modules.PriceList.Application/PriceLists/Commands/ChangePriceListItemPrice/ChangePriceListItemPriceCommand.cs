using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.ChangePriceListItemPrice;

public sealed record ChangePriceListItemPriceCommand(Guid PriceListId, Guid ProductId, decimal MinQuantity, decimal NewUnitPrice)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "ChangeItemPrice";
    public string? EntityId => PriceListId.ToString();
}

public sealed class ChangePriceListItemPriceCommandValidator : AbstractValidator<ChangePriceListItemPriceCommand>
{
    public ChangePriceListItemPriceCommandValidator()
    {
        RuleFor(x => x.PriceListId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.NewUnitPrice).GreaterThanOrEqualTo(0);
    }
}

public sealed class ChangePriceListItemPriceCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangePriceListItemPriceCommand>
{
    public async Task Handle(ChangePriceListItemPriceCommand request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        priceList.ChangeItemPrice(request.ProductId, request.MinQuantity, request.NewUnitPrice, currentUser.UserId);
        priceListRepository.Update(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
