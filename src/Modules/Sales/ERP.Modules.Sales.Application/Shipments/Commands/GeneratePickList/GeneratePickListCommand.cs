using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Commands.GeneratePickList;

/// <summary>"Generate Pick List" - Draft -> Picking. The pick list is simply the Shipment's own lines
/// (Product/Quantity/Warehouse); no separate PickList document is generated.</summary>
public sealed record GeneratePickListCommand(Guid ShipmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "GeneratePickList";
    public string? EntityId => ShipmentId.ToString();
}

public sealed class GeneratePickListCommandValidator : AbstractValidator<GeneratePickListCommand>
{
    public GeneratePickListCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class GeneratePickListCommandHandler(
    ShipmentRepository shipmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<GeneratePickListCommand>
{
    public async Task Handle(GeneratePickListCommand request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        shipment.GeneratePickList(currentUser.UserId);
        shipmentRepository.Update(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
