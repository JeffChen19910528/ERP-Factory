using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using ERP.Modules.Sales.Application.ShipmentRequests.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Queries.GetShipmentRequestById;

public sealed record GetShipmentRequestByIdQuery(Guid ShipmentRequestId) : IQuery<ShipmentRequestDto>;

public sealed class GetShipmentRequestByIdQueryHandler(ShipmentRequestRepository shipmentRequestRepository)
    : IRequestHandler<GetShipmentRequestByIdQuery, ShipmentRequestDto>
{
    public async Task<ShipmentRequestDto> Handle(GetShipmentRequestByIdQuery request, CancellationToken cancellationToken)
    {
        var shipmentRequest = await shipmentRequestRepository.GetByIdAsync(request.ShipmentRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("ShipmentRequest", request.ShipmentRequestId);

        return shipmentRequest.ToDto();
    }
}
