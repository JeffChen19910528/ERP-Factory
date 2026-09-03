using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.Commands.CompleteStockTransfer;

/// <summary>
/// The explicit, distinct action that physically executes an Approved Stock Transfer - for every line,
/// posts a Goods Issue at SourceWarehouseId then a Goods Receipt at DestinationWarehouseId, both via the
/// existing, unmodified IInventoryPostingService, and only after every line's both calls succeed calls
/// Complete(). This is never triggered automatically by the Workflow outcome - mirrors
/// CompleteStockAdjustmentCommand/CompleteCycleCountPlanCommand exactly. Because Stock Transfer is itself
/// part of the Inventory module, IInventoryPostingService here is called directly (no HTTP hop, no
/// duplicate port) - the real Application-layer interface, reused completely unchanged from Phase 4.5
/// (Receipt) and Purchase Return (Issue).
/// </summary>
public sealed record CompleteStockTransferCommand(Guid StockTransferId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockTransfer";
    public string Action => "Complete";
    public string? EntityId => StockTransferId.ToString();
}

public sealed class CompleteStockTransferCommandValidator : AbstractValidator<CompleteStockTransferCommand>
{
    public CompleteStockTransferCommandValidator() => RuleFor(x => x.StockTransferId).NotEmpty();
}

public sealed class CompleteStockTransferCommandHandler(
    IStockTransferRepository transferRepository,
    IInventoryPostingService inventoryPostingService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompleteStockTransferCommand>
{
    public async Task Handle(CompleteStockTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transfer = await transferRepository.GetByIdAsync(request.StockTransferId, cancellationToken)
            ?? throw new EntityNotFoundException("StockTransfer", request.StockTransferId);

        transfer.EnsureBelongsToCompany(companyId);

        foreach (var line in transfer.Lines)
        {
            await inventoryPostingService.PostIssueAsync(
                new PostIssueRequest(
                    currentUser.TenantId, companyId, line.ProductId, transfer.SourceWarehouseId, line.Quantity, line.LotNumber,
                    transfer.TransferDate, "Inventory.StockTransferLine", line.Id, line.Remark, currentUser.UserId, line.BatchNumber),
                cancellationToken);

            await inventoryPostingService.PostReceiptAsync(
                new PostReceiptRequest(
                    currentUser.TenantId, companyId, line.ProductId, transfer.DestinationWarehouseId, line.Quantity, line.LotNumber,
                    line.BatchNumber, null, transfer.TransferDate, "Inventory.StockTransferLine", line.Id, line.Remark, currentUser.UserId),
                cancellationToken);
        }

        transfer.Complete(currentUser.UserId);

        transferRepository.Update(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
