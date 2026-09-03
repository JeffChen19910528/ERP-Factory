using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Lots.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Commands.UpdateLotDetails;

public sealed record UpdateLotDetailsCommand(
    Guid LotId, DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierLotNumber, string? Remark)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Lot";
    public string Action => "UpdateDetails";
    public string? EntityId => LotId.ToString();
}

public sealed class UpdateLotDetailsCommandValidator : AbstractValidator<UpdateLotDetailsCommand>
{
    public UpdateLotDetailsCommandValidator() => RuleFor(x => x.LotId).NotEmpty();
}

public sealed class UpdateLotDetailsCommandHandler(
    ILotRepository lotRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<UpdateLotDetailsCommand>
{
    public async Task Handle(UpdateLotDetailsCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var lot = await lotRepository.GetByIdAsync(request.LotId, cancellationToken)
            ?? throw new EntityNotFoundException("Lot", request.LotId);

        lot.EnsureBelongsToCompany(companyId);
        lot.UpdateDetails(request.ManufacturingDate, request.ExpirationDate, request.SupplierLotNumber, request.Remark, currentUser.UserId);

        lotRepository.Update(lot);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
