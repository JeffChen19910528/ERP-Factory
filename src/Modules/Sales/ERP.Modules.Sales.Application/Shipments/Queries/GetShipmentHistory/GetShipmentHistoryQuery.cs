using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;

namespace ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentHistory;

public sealed record GetShipmentHistoryQuery(Guid ShipmentId) : IQuery<IReadOnlyCollection<ShipmentHistoryEntryDto>>;

public sealed class GetShipmentHistoryQueryHandler(ShipmentRepository shipmentRepository)
    : IRequestHandler<GetShipmentHistoryQuery, IReadOnlyCollection<ShipmentHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<ShipmentHistoryEntryDto>> Handle(GetShipmentHistoryQuery request, CancellationToken cancellationToken)
    {
        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        return shipment.History.OrderBy(h => h.OccurredAt)
            .Select(h => new ShipmentHistoryEntryDto(h.Id, h.Action.ToString(), h.OperatorId, h.WarehouseId, h.CarrierName, h.TrackingNumber, h.Status.ToString(), h.Reason, h.OccurredAt))
            .ToArray();
    }
}
