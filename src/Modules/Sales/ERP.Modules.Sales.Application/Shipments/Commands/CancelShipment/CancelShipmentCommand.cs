using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Commands.CancelShipment;

/// <summary>No Inventory rollback is needed here - stock is only ever issued at the Ship() transition
/// (ShipOrderCommand), and Cancel is blocked once a Shipment reaches Shipped, so a cancellable
/// Shipment can never have touched real stock.</summary>
public sealed record CancelShipmentCommand(Guid ShipmentId, string? Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "Cancel";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class CancelShipmentCommandValidator : AbstractValidator<CancelShipmentCommand>
{
    public CancelShipmentCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class CancelShipmentCommandHandler(
    ShipmentRepository shipmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelShipmentCommand>
{
    public async Task Handle(CancelShipmentCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.Cancel(request.Reason, currentUser.UserId);
        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
