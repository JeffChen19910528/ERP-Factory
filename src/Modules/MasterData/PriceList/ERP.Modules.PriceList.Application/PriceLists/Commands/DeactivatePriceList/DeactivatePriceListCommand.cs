using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.DeactivatePriceList;

public sealed record DeactivatePriceListCommand(Guid PriceListId) : ICommand, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "Deactivate";
    public string? EntityId => PriceListId.ToString();
}

public sealed class DeactivatePriceListCommandValidator : AbstractValidator<DeactivatePriceListCommand>
{
    public DeactivatePriceListCommandValidator() => RuleFor(x => x.PriceListId).NotEmpty();
}

public sealed class DeactivatePriceListCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivatePriceListCommand>
{
    public async Task Handle(DeactivatePriceListCommand request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        priceList.Deactivate(currentUser.UserId);
        priceListRepository.Update(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
