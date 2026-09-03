using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CycleCountPlanAggregate = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;
using CycleCountTaskInput = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountTaskInput;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.CreateCycleCountPlan;

/// <summary>One requested item to count: which Product/Lot/Batch. SystemQuantity is never accepted here -
/// the handler resolves it server-side (Rule: "System Quantity capture is at Create time").</summary>
public sealed record CreateCycleCountTaskInput(Guid ProductId, string? LotNumber, string? BatchNumber, string? Remark);

public sealed record CreateCycleCountPlanCommand(
    Guid WarehouseId, DateOnly PlanDate, string? Remark, IReadOnlyCollection<CreateCycleCountTaskInput> Tasks)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCycleCountPlanCommandValidator : AbstractValidator<CreateCycleCountPlanCommand>
{
    public CreateCycleCountPlanCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Tasks).NotEmpty();
        RuleForEach(x => x.Tasks).ChildRules(task => task.RuleFor(t => t.ProductId).NotEmpty());
    }
}

/// <summary>
/// The one handler in this feature that reads IStockItemRepository directly (same module, not a boundary
/// crossing) - to resolve each Task's SystemQuantity via the same exact-lot lookup PostReceiptAsync already
/// uses, before calling CycleCountPlan.Create. This is the read-only exception to "Cycle Count shall never
/// modify stock directly" - it reads StockItem, it never writes it.
/// </summary>
public sealed class CreateCycleCountPlanCommandHandler(
    ICycleCountPlanRepository planRepository,
    IStockItemRepository stockItemRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICycleCountNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCycleCountPlanCommand, Guid>
{
    public async Task<Guid> Handle(CreateCycleCountPlanCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cycle Count Plan.");

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active to count.");
        }

        var tasks = new List<CycleCountTaskInput>();
        foreach (var task in request.Tasks)
        {
            var product = await productValidationService.GetAsync(task.ProductId, cancellationToken);
            if (!product.Exists)
            {
                throw new DomainException("PRODUCT_NOT_FOUND", $"Product '{task.ProductId}' does not exist.");
            }

            var matchingLot = await stockItemRepository.GetByLotAsync(companyId, task.ProductId, request.WarehouseId, task.LotNumber, cancellationToken);
            var systemQuantity = matchingLot?.OnHandQuantity ?? 0m;

            tasks.Add(new CycleCountTaskInput(task.ProductId, task.LotNumber, task.BatchNumber, systemQuantity, task.Remark));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var plan = CycleCountPlanAggregate.Create(
            currentUser.TenantId, companyId, code, request.WarehouseId, request.PlanDate, currentUser.UserId,
            currentUser.UserName, request.Remark, tasks, currentUser.UserId);

        planRepository.Add(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return plan.Id;
    }
}
