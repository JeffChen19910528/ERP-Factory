using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.ActivatePriceList;

public sealed record ActivatePriceListCommand(Guid PriceListId) : ICommand, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "Activate";
    public string? EntityId => PriceListId.ToString();
}

public sealed class ActivatePriceListCommandValidator : AbstractValidator<ActivatePriceListCommand>
{
    public ActivatePriceListCommandValidator() => RuleFor(x => x.PriceListId).NotEmpty();
}

public sealed class ActivatePriceListCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivatePriceListCommand>
{
    public async Task Handle(ActivatePriceListCommand request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        priceList.Activate(currentUser.UserId);
        priceListRepository.Update(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
