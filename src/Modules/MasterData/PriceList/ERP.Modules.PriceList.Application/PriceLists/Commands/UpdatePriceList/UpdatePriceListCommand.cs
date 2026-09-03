using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.UpdatePriceList;

public sealed record UpdatePriceListCommand(Guid PriceListId, string Name, DateOnly EffectiveFrom, DateOnly? EffectiveTo)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "Update";
    public string? EntityId => PriceListId.ToString();
}

public sealed class UpdatePriceListCommandValidator : AbstractValidator<UpdatePriceListCommand>
{
    public UpdatePriceListCommandValidator()
    {
        RuleFor(x => x.PriceListId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdatePriceListCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdatePriceListCommand>
{
    public async Task Handle(UpdatePriceListCommand request, CancellationToken cancellationToken)
    {
        var priceList = await priceListRepository.GetByIdAsync(request.PriceListId, cancellationToken)
            ?? throw new EntityNotFoundException("PriceList", request.PriceListId);

        priceList.Update(request.Name, request.EffectiveFrom, request.EffectiveTo, currentUser.UserId);
        priceListRepository.Update(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
