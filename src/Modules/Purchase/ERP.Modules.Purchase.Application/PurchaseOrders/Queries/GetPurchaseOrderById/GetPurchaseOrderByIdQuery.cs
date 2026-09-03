using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseOrders.Dtos;
using ERP.Modules.Purchase.Application.PurchaseOrders.Mapping;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Queries.GetPurchaseOrderById;

public sealed record GetPurchaseOrderByIdQuery(Guid PurchaseOrderId) : IQuery<PurchaseOrderDto>;

/// <summary>Verifies Company ownership before returning the record - see PurchaseOrderCompanyGuard's own
/// doc comment (mirrors GetSupplierQuotationByIdQueryHandler's own precedent, applied from the start).</summary>
public sealed class GetPurchaseOrderByIdQueryHandler(IPurchaseOrderRepository purchaseOrderRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPurchaseOrderByIdQuery, PurchaseOrderDto>
{
    public async Task<PurchaseOrderDto> Handle(GetPurchaseOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var order = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        order.EnsureBelongsToCompany(companyId);

        return order.ToDto();
    }
}
