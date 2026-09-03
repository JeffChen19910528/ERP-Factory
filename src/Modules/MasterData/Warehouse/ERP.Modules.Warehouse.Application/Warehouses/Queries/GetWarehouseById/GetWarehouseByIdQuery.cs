using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Warehouse.Application.Warehouses.Dtos;
using ERP.Modules.Warehouse.Application.Warehouses.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Queries.GetWarehouseById;

public sealed record GetWarehouseByIdQuery(Guid WarehouseId) : IQuery<WarehouseDto>;

public sealed class GetWarehouseByIdQueryHandler(WarehouseRepository warehouseRepository)
    : IRequestHandler<GetWarehouseByIdQuery, WarehouseDto>
{
    public async Task<WarehouseDto> Handle(GetWarehouseByIdQuery request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        return warehouse.ToDto();
    }
}
