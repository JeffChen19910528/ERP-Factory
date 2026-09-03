using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.Transactions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.CompleteCycleCountPlan;

/// <summary>
/// The explicit, distinct action that physically executes an Approved Cycle Count Plan - for every Task
/// with a non-zero Variance, posts one Inventory Adjustment via
/// IInventoryPostingService.PostAdjustmentAsync (Direction.In for a surplus, Direction.Out for a shortage),
/// and only after every such Task succeeds calls Complete(). Tasks with Variance == 0 are skipped entirely -
/// nothing is posted for a Task that confirmed the book was already correct. This is never triggered
/// automatically by the Workflow outcome - see
/// docs/specifications/usecases/inventory/CycleCount.md's "Status Lifecycle" reasoning for why Approved and
/// Completed are deliberately separate, independently reachable states, mirroring
/// CompletePurchaseReturnCommand exactly. Because Cycle Count is itself part of the Inventory module,
/// IInventoryPostingService here is called directly (no HTTP hop, no duplicate port) - the real
/// Application-layer interface, not a cross-module copy.
/// </summary>
public sealed record CompleteCycleCountPlanCommand(Guid CycleCountPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "Complete";
    public string? EntityId => CycleCountPlanId.ToString();
}

public sealed class CompleteCycleCountPlanCommandValidator : AbstractValidator<CompleteCycleCountPlanCommand>
{
    public CompleteCycleCountPlanCommandValidator() => RuleFor(x => x.CycleCountPlanId).NotEmpty();
}

public sealed class CompleteCycleCountPlanCommandHandler(
    ICycleCountPlanRepository planRepository,
    IInventoryPostingService inventoryPostingService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteCycleCountPlanCommand>
{
    public async Task Handle(CompleteCycleCountPlanCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);

        foreach (var task in plan.Tasks)
        {
            if (task.Variance is null or 0m)
            {
                continue;
            }

            var direction = task.Variance > 0 ? InventoryTransactionDirection.In : InventoryTransactionDirection.Out;
            var quantity = Math.Abs(task.Variance.Value);

            await inventoryPostingService.PostAdjustmentAsync(
                new PostAdjustmentRequest(
                    currentUser.TenantId, companyId, task.ProductId, plan.WarehouseId, quantity, task.LotNumber,
                    direction, plan.PlanDate, "Inventory.CycleCountTask", task.Id, task.Remark, currentUser.UserId, task.BatchNumber),
                cancellationToken);
        }

        plan.Complete(currentUser.UserId);

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
