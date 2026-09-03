using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;
using ICostAdjustmentRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostAdjustmentRepository;
using SharedInventoryCostAdjusted = global::ERP.BuildingBlocks.Application.Inventory.InventoryCostAdjusted;

namespace ERP.Modules.Inventory.Application.Costing.Commands.CreateCostAdjustment;

/// <summary>The one deliberate escape hatch for a manual monetary correction to inventory value - additive
/// and immutable, never an edit to a computed value (Business Rule 8). Never touches CostingPolicy's own
/// snapshot fields or CostLayer rows - it is a standalone auditable fact, picked up by Inventory Value
/// History and Cost Inquiry reporting alongside the replay-derived figures, not merged into them.</summary>
public sealed record CreateCostAdjustmentCommand(
    Guid ProductId, Guid WarehouseId, decimal Amount, string Reason, DateTimeOffset AdjustedAt, Guid? CurrencyId = null)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CostAdjustment";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCostAdjustmentCommandValidator : AbstractValidator<CreateCostAdjustmentCommand>
{
    public CreateCostAdjustmentCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Amount).NotEqual(0m);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

/// <summary><paramref name="publisher"/> is optional (defaults to null) purely so every existing test call
/// site constructing this handler with 6 positional arguments keeps compiling unchanged - dependency
/// injection always supplies the real IPublisher in production. After SaveChangesAsync, additionally
/// publishes the shared, cross-module ERP.BuildingBlocks.Application.Inventory.InventoryCostAdjusted
/// notification (General Ledger's own Business Rule 10, docs/specifications/usecases/finance/
/// GeneralLedger.md) alongside the unchanged internal domain event CostAdjustment.Create already raises -
/// purely additive, never a replacement.</summary>
public sealed class CreateCostAdjustmentCommandHandler(
    ICostAdjustmentRepository costAdjustmentRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    IPublisher? publisher = null) : IRequestHandler<CreateCostAdjustmentCommand, Guid>
{
    public async Task<Guid> Handle(CreateCostAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cost Adjustment.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (request.CurrencyId.HasValue)
        {
            var currency = await currencyValidationService.GetAsync(request.CurrencyId.Value, cancellationToken);
            if (!currency.Exists)
            {
                throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
            }
        }

        var adjustment = CostAdjustmentAggregate.Create(
            currentUser.TenantId, companyId, request.ProductId, request.WarehouseId, request.Amount, request.Reason,
            request.AdjustedAt, currentUser.UserId, request.CurrencyId);

        costAdjustmentRepository.Add(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (publisher is not null)
        {
            await publisher.Publish(
                new SharedInventoryCostAdjusted(
                    adjustment.Id, adjustment.TenantId, companyId, request.ProductId, request.WarehouseId, request.Amount,
                    request.CurrencyId, request.Reason.Trim(), request.AdjustedAt),
                cancellationToken);
        }

        return adjustment.Id;
    }
}
