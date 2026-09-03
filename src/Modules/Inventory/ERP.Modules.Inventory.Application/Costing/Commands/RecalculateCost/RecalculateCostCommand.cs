using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;
using ICostLayerRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostLayerRepository;
using IInventoryTransactionRepository = global::ERP.Modules.Inventory.Domain.Transactions.IInventoryTransactionRepository;
using SharedInventoryValuePosted = global::ERP.BuildingBlocks.Application.Inventory.InventoryValuePosted;

namespace ERP.Modules.Inventory.Application.Costing.Commands.RecalculateCost;

/// <summary>Cost Recalculation - the only write path for CostingPolicy's own computed cost fields and for
/// every CostLayer row (Business Rule: "Cost calculation must be reproducible"). Always a full replay of
/// every InventoryTransaction for this Product/Warehouse, never an incremental update - existing CostLayer
/// rows are entirely removed and rebuilt from scratch every time, which is what makes recalculating twice in
/// a row (with unchanged history) yield identical results (see
/// docs/specifications/usecases/inventory/InventoryCosting.md's "Cost Recalculation" rule). Not applicable to
/// Standard Cost - Standard valuation is computed live at query time, never replayed or persisted as
/// layers.</summary>
public sealed record RecalculateCostCommand(Guid CostingPolicyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CostingPolicy";
    public string Action => "Recalculate";
    public string? EntityId => CostingPolicyId.ToString();
}

public sealed class RecalculateCostCommandValidator : AbstractValidator<RecalculateCostCommand>
{
    public RecalculateCostCommandValidator() => RuleFor(x => x.CostingPolicyId).NotEmpty();
}

/// <summary><paramref name="publisher"/> is optional (defaults to null) purely so every existing test call
/// site constructing this handler with 5 positional arguments keeps compiling unchanged - dependency
/// injection always supplies the real IPublisher in production. After SaveChangesAsync, additionally
/// publishes the shared, cross-module ERP.BuildingBlocks.Application.Inventory.InventoryValuePosted
/// notification (General Ledger's own Business Rule 10, docs/specifications/usecases/finance/
/// GeneralLedger.md) alongside the unchanged internal domain event CostingPolicy.ApplyRecalculationSnapshot
/// already raises - purely additive, never a replacement.</summary>
public sealed class RecalculateCostCommandHandler(
    ICostingPolicyRepository costingPolicyRepository,
    ICostLayerRepository costLayerRepository,
    IInventoryTransactionRepository inventoryTransactionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    IPublisher? publisher = null) : IRequestHandler<RecalculateCostCommand>
{
    public async Task Handle(RecalculateCostCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByIdAsync(request.CostingPolicyId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.CostingPolicyId);

        policy.EnsureBelongsToCompany(companyId);

        if (policy.Method == CostingMethod.Standard)
        {
            throw new BusinessRuleViolationException(
                "COSTING_POLICY_STANDARD_NOT_RECALCULABLE", "Standard Cost is never replayed - it is computed live from the current on-hand quantity.");
        }

        var transactions = await inventoryTransactionRepository.GetOrderedByProductWarehouseAsync(
            companyId, policy.ProductId, policy.WarehouseId, cancellationToken);

        var result = CostRecalculationService.Recalculate(policy.Method, transactions);

        await costLayerRepository.RemoveAllForProductWarehouseAsync(companyId, policy.ProductId, policy.WarehouseId, cancellationToken);

        foreach (var layer in result.Layers)
        {
            var newLayer = CostLayerAggregate.Create(
                currentUser.TenantId, companyId, policy.ProductId, policy.WarehouseId, layer.LotNumber, layer.Quantity,
                layer.UnitCost, layer.ReceivedDate, layer.ReferenceType, layer.ReferenceId, currentUser.UserId, policy.CurrencyId);

            // Create always starts a layer at full RemainingQuantity = Quantity - bring it down to the
            // replay's own surviving remainder for a layer that was only partially consumed.
            var alreadyConsumed = layer.Quantity - layer.RemainingQuantity;
            if (alreadyConsumed > 0)
            {
                newLayer.Consume(alreadyConsumed, currentUser.UserId);
            }

            costLayerRepository.Add(newLayer);
        }

        var recalculatedAt = DateTimeOffset.UtcNow;
        policy.ApplyRecalculationSnapshot(result.OnHandQuantity, result.AverageCost, result.TotalValue, recalculatedAt, currentUser.UserId);

        costingPolicyRepository.Update(policy);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (publisher is not null)
        {
            await publisher.Publish(
                new SharedInventoryValuePosted(
                    policy.Id, policy.TenantId, companyId, policy.ProductId, policy.WarehouseId, policy.Method.ToString(),
                    result.OnHandQuantity, result.AverageCost, result.TotalValue, policy.CurrencyId, recalculatedAt),
                cancellationToken);
        }
    }
}
