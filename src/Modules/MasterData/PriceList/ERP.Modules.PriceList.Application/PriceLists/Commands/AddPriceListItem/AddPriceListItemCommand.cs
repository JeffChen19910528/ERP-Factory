using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.AddPriceListItem;

public sealed record AddPriceListItemCommand(Guid PriceListId, Guid ProductId, decimal UnitPrice, decimal MinQuantity)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "AddItem";
    public string? EntityId => PriceListId.ToString();
}

public sealed class AddPriceListItemCommandValidator : AbstractValidator<AddPriceListItemCommand>
{
    public AddPriceListItemCommandValidator()
    {
        RuleFor(x => x.PriceListId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MinQuantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class AddPriceListItemCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddPriceListItemCommand>
{
    public async Task Handle(AddPriceListItemCommand request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        priceList.AddItem(request.ProductId, request.UnitPrice, request.MinQuantity, currentUser.UserId);
        priceListRepository.Update(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
