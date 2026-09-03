using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Commands.ConfirmDelivery;

public sealed record ConfirmDeliveryCommand(Guid ShipmentId, DateOnly ActualDeliveryDate, string? DeliveryNote) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "ConfirmDelivery";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class ConfirmDeliveryCommandValidator : AbstractValidator<ConfirmDeliveryCommand>
{
    public ConfirmDeliveryCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class ConfirmDeliveryCommandHandler(
    ShipmentRepository shipmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ConfirmDeliveryCommand>
{
    public async Task Handle(ConfirmDeliveryCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.ConfirmDelivery(request.ActualDeliveryDate, request.DeliveryNote, currentUser.UserId);
        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
