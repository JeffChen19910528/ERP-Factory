using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.Modules.Sales.Application.Shipments.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentStatus;

public sealed record GetShipmentStatusQuery(Guid ShipmentId) : IQuery<ShipmentStatusDto>;

public sealed class GetShipmentStatusQueryHandler(ShipmentRepository shipmentRepository)
    : IRequestHandler<GetShipmentStatusQuery, ShipmentStatusDto>
{
    public async Task<ShipmentStatusDto> Handle(GetShipmentStatusQuery request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        return shipment.ToStatusDto();
    }
}
