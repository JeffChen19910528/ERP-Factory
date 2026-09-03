using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using IInventoryTransactionRepository = global::ERP.Modules.Inventory.Domain.Transactions.IInventoryTransactionRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValueHistory;

public sealed record GetInventoryValueHistoryQuery(Guid ProductId, Guid WarehouseId) : IQuery<IReadOnlyCollection<InventoryValueHistoryEntryDto>>;

public sealed class GetInventoryValueHistoryQueryHandler(
    ICostingPolicyRepository costingPolicyRepository,
    IInventoryTransactionRepository inventoryTransactionRepository,
    ICurrentUserContext currentUser) : IRequestHandler<GetInventoryValueHistoryQuery, IReadOnlyCollection<InventoryValueHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<InventoryValueHistoryEntryDto>> Handle(
        GetInventoryValueHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByProductWarehouseAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.ProductId);

        var transactions = await inventoryTransactionRepository.GetOrderedByProductWarehouseAsync(
            companyId, request.ProductId, request.WarehouseId, cancellationToken);

        return InventoryValueHistoryProjector.Project(policy.Method, policy.StandardCost, transactions);
    }
}
