using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Commands.ConfirmPacking;

public sealed record ConfirmPackingCommand(Guid ShipmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "ConfirmPacking";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class ConfirmPackingCommandValidator : AbstractValidator<ConfirmPackingCommand>
{
    public ConfirmPackingCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class ConfirmPackingCommandHandler(
    ShipmentRepository shipmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ConfirmPackingCommand>
{
    public async Task Handle(ConfirmPackingCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.ConfirmPacking(currentUser.UserId);
        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
