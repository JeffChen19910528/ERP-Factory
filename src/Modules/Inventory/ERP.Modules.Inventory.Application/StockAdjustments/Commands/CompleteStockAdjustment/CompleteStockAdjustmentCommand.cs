using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.Modules.Inventory.Domain.StockAdjustments;
using ERP.Modules.Inventory.Domain.Transactions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Commands.CompleteStockAdjustment;

/// <summary>
/// The explicit, distinct action that physically executes an Approved Stock Adjustment - for every line,
/// posts one Inventory Adjustment via the existing, unmodified
/// IInventoryPostingService.PostAdjustmentAsync (Direction.In for Positive, Direction.Out for Negative), and
/// only after every line succeeds calls Complete(). This is never triggered automatically by the Workflow
/// outcome - see docs/specifications/usecases/inventory/StockAdjustment.md's "Status Lifecycle" reasoning,
/// mirroring CompleteCycleCountPlanCommand/CompletePurchaseReturnCommand exactly. Because Stock Adjustment
/// is itself part of the Inventory module, IInventoryPostingService here is called directly (no HTTP hop,
/// no duplicate port) - the real Application-layer interface, reused completely unchanged from Cycle
/// Count's own activation.
/// </summary>
public sealed record CompleteStockAdjustmentCommand(Guid StockAdjustmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockAdjustment";
    public string Action => "Complete";
    public string? EntityId => StockAdjustmentId.ToString();
}

public sealed class CompleteStockAdjustmentCommandValidator : AbstractValidator<CompleteStockAdjustmentCommand>
{
    public CompleteStockAdjustmentCommandValidator() => RuleFor(x => x.StockAdjustmentId).NotEmpty();
}

public sealed class CompleteStockAdjustmentCommandHandler(
    IStockAdjustmentRepository adjustmentRepository,
    IInventoryPostingService inventoryPostingService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteStockAdjustmentCommand>
{
    public async Task Handle(CompleteStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var adjustment = await adjustmentRepository.GetByIdAsync(request.StockAdjustmentId, cancellationToken)
            ?? throw new EntityNotFoundException("StockAdjustment", request.StockAdjustmentId);

        adjustment.EnsureBelongsToCompany(companyId);

        foreach (var line in adjustment.Lines)
        {
            var direction = line.Direction == StockAdjustmentDirection.Positive
                ? InventoryTransactionDirection.In
                : InventoryTransactionDirection.Out;

            await inventoryPostingService.PostAdjustmentAsync(
                new PostAdjustmentRequest(
                    currentUser.TenantId, companyId, line.ProductId, line.WarehouseId, line.Quantity, line.LotNumber,
                    direction, DateOnly.FromDateTime(DateTime.UtcNow), "Inventory.StockAdjustmentLine", line.Id, line.Remark,
                    currentUser.UserId, line.BatchNumber),
                cancellationToken);
        }

        adjustment.Complete(currentUser.UserId);

        adjustmentRepository.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
