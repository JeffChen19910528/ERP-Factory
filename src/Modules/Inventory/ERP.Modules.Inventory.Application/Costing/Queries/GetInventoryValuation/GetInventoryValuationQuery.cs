using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Costing.Dtos;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Costing.Queries.GetInventoryValuation;

/// <summary>Cost Inquiry / Inventory Valuation - Standard Cost is computed live (current on-hand quantity x
/// StandardCost) since it is never replayed or persisted as layers; Fifo/Average read the CostingPolicy's own
/// last-recalculation snapshot (see docs/specifications/usecases/inventory/InventoryCosting.md's "Inventory
/// Valuation" and "Cost Inquiry" rules).</summary>
public sealed record GetInventoryValuationQuery(Guid ProductId, Guid WarehouseId) : IQuery<InventoryValuationDto>;

public sealed class GetInventoryValuationQueryHandler(
    ICostingPolicyRepository costingPolicyRepository, IStockItemRepository stockItemRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetInventoryValuationQuery, InventoryValuationDto>
{
    public async Task<InventoryValuationDto> Handle(GetInventoryValuationQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByProductWarehouseAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.ProductId);

        if (policy.Method == CostingMethod.Standard)
        {
            var onHandQuantity = await stockItemRepository.GetOnHandQuantityAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken);
            var standardCost = policy.StandardCost ?? 0m;

            return new InventoryValuationDto(
                request.ProductId, request.WarehouseId, policy.Method.ToString(), onHandQuantity, standardCost,
                onHandQuantity * standardCost, policy.CurrencyId, DateTimeOffset.UtcNow);
        }

        return new InventoryValuationDto(
            request.ProductId, request.WarehouseId, policy.Method.ToString(), policy.LastRecalculatedOnHandQuantity,
            policy.LastRecalculatedAverageCost, policy.LastRecalculatedTotalValue, policy.CurrencyId, policy.LastRecalculatedAt);
    }
}
