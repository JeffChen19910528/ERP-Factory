using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.Modules.Sales.Application.Shipments.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDetail;

public sealed record GetShipmentDetailQuery(Guid ShipmentId) : IQuery<ShipmentDto>;

public sealed class GetShipmentDetailQueryHandler(ShipmentRepository shipmentRepository)
    : IRequestHandler<GetShipmentDetailQuery, ShipmentDto>
{
    public async Task<ShipmentDto> Handle(GetShipmentDetailQuery request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        return shipment.ToDto();
    }
}
