using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Commands.CloseLot;

public sealed record CloseLotCommand(Guid LotId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Lot";
    public string Action => "Close";
    public string? EntityId => LotId.ToString();
}

public sealed class CloseLotCommandValidator : AbstractValidator<CloseLotCommand>
{
    public CloseLotCommandValidator() => RuleFor(x => x.LotId).NotEmpty();
}

public sealed class CloseLotCommandHandler(
    ILotRepository lotRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CloseLotCommand>
{
    public async Task Handle(CloseLotCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);
        lot.Close(currentUser.UserId);

        lotRepository.Update(lot);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
