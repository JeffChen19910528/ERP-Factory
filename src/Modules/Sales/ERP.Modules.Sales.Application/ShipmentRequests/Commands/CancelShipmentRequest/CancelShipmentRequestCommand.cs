using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Commands.CancelShipmentRequest;

public sealed record CancelShipmentRequestCommand(Guid ShipmentRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "ShipmentRequest";
    public string Action => "Cancel";
    public string? EntityId => ShipmentRequestId.ToString();
}

public sealed class CancelShipmentRequestCommandValidator : AbstractValidator<CancelShipmentRequestCommand>
{
    public CancelShipmentRequestCommandValidator() => RuleFor(x => x.ShipmentRequestId).NotEmpty();
}

public sealed class CancelShipmentRequestCommandHandler(
    ShipmentRequestRepository shipmentRequestRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelShipmentRequestCommand>
{
    public async Task Handle(CancelShipmentRequestCommand request, CancellationToken cancellationToken)
    {
        var shipmentRequest = await shipmentRequestRepository.GetByIdAsync(request.ShipmentRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("ShipmentRequest", request.ShipmentRequestId);

        shipmentRequest.Cancel(currentUser.UserId);
        shipmentRequestRepository.Update(shipmentRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
