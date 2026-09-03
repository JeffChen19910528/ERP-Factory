using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Commands.ConfirmPicking;

public sealed record ConfirmPickingCommand(Guid ShipmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "ConfirmPicking";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class ConfirmPickingCommandValidator : AbstractValidator<ConfirmPickingCommand>
{
    public ConfirmPickingCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class ConfirmPickingCommandHandler(
    ShipmentRepository shipmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ConfirmPickingCommand>
{
    public async Task Handle(ConfirmPickingCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.ConfirmPicking(currentUser.UserId);
        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
