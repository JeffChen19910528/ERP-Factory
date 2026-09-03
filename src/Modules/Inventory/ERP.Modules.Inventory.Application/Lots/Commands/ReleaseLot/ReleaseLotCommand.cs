using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Commands.ReleaseLot;

public sealed record ReleaseLotCommand(Guid LotId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Lot";
    public string Action => "Release";
    public string? EntityId => LotId.ToString();
}

public sealed class ReleaseLotCommandValidator : AbstractValidator<ReleaseLotCommand>
{
    public ReleaseLotCommandValidator() => RuleFor(x => x.LotId).NotEmpty();
}

public sealed class ReleaseLotCommandHandler(
    ILotRepository lotRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReleaseLotCommand>
{
    public async Task Handle(ReleaseLotCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);
        lot.Release(currentUser.UserId);

        lotRepository.Update(lot);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
