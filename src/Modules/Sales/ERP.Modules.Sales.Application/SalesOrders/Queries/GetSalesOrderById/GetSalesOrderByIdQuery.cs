using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.Modules.Sales.Application.SalesOrders.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.Queries.GetSalesOrderById;

public sealed record GetSalesOrderByIdQuery(Guid SalesOrderId) : IQuery<SalesOrderDto>;

public sealed class GetSalesOrderByIdQueryHandler(SalesOrderRepository salesOrderRepository)
    : IRequestHandler<GetSalesOrderByIdQuery, SalesOrderDto>
{
    public async Task<SalesOrderDto> Handle(GetSalesOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        return order.ToDto();
    }
}
