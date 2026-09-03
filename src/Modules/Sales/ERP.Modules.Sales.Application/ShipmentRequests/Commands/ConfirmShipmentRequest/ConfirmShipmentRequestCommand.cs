using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Commands.ConfirmShipmentRequest;

public sealed record ConfirmShipmentRequestCommand(Guid ShipmentRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "ShipmentRequest";
    public string Action => "Confirm";
    public string? EntityId => ShipmentRequestId.ToString();
}

public sealed class ConfirmShipmentRequestCommandValidator : AbstractValidator<ConfirmShipmentRequestCommand>
{
    public ConfirmShipmentRequestCommandValidator() => RuleFor(x => x.ShipmentRequestId).NotEmpty();
}

public sealed class ConfirmShipmentRequestCommandHandler(
    ShipmentRequestRepository shipmentRequestRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ConfirmShipmentRequestCommand>
{
    public async Task Handle(ConfirmShipmentRequestCommand request, CancellationToken cancellationToken)
    {
        var shipmentRequest = await shipmentRequestRepository.GetByIdAsync(request.ShipmentRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("ShipmentRequest", request.ShipmentRequestId);

        shipmentRequest.Confirm(currentUser.UserId);
        shipmentRequestRepository.Update(shipmentRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
