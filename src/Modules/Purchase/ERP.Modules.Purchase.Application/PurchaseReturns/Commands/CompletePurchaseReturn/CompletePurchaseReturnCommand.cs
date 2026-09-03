using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseReturns.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CompletePurchaseReturn;

/// <summary>
/// The explicit, distinct action that physically executes an Approved Purchase Return - posts one
/// Inventory Issue transaction per line via IInventoryPostingService.PostIssueAsync, and only after every
/// line succeeds calls MarkReturned(). This is never triggered automatically by the Workflow outcome (see
/// docs/specifications/usecases/purchase/PurchaseReturn.md's "Status Lifecycle" section for why Approved
/// and Returned are deliberately separate, independently reachable states). If any posting call fails
/// partway through, the exception propagates, no status change is persisted, and the lines that already
/// posted remain posted (idempotent by their own ReferenceId), so a later retry only re-attempts the failed
/// line - the same accepted "at-least-once, idempotent per-line" shape GoodsReceiptWorkflowOutcomeHandler
/// already documents.
/// </summary>
public sealed record CompletePurchaseReturnCommand(Guid PurchaseReturnId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseReturn";
    public string Action => "Complete";
    public string? EntityId => PurchaseReturnId.ToString();
}

public sealed class CompletePurchaseReturnCommandValidator : AbstractValidator<CompletePurchaseReturnCommand>
{
    public CompletePurchaseReturnCommandValidator() => RuleFor(x => x.PurchaseReturnId).NotEmpty();
}

public sealed class CompletePurchaseReturnCommandHandler(
    IPurchaseReturnRepository purchaseReturnRepository,
    IInventoryPostingService inventoryPostingService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CompletePurchaseReturnCommand>
{
    public async Task Handle(CompletePurchaseReturnCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseReturn = await purchaseReturnRepository.GetByIdAsync(request.PurchaseReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseReturn", request.PurchaseReturnId);

        purchaseReturn.EnsureBelongsToCompany(companyId);

        foreach (var line in purchaseReturn.Lines)
        {
            await inventoryPostingService.PostIssueAsync(
                new PostPurchaseReturnLineRequest(
                    line.ProductId, line.WarehouseId, line.Quantity, line.LotNumber, purchaseReturn.ReturnDate, line.Id,
                    line.Remark),
                cancellationToken);
        }

        purchaseReturn.MarkReturned(currentUser.UserId);

        purchaseReturnRepository.Update(purchaseReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
