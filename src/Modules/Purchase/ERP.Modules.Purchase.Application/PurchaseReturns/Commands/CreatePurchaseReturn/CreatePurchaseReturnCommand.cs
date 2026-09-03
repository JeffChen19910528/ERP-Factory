using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.SearchPurchaseReturns;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using GoodsReceiptStatus = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceiptStatus;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;
using PurchaseReturnAggregate = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;
using PurchaseReturnLineInput = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturnLineInput;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CreatePurchaseReturn;

/// <summary>One requested line: which Goods Receipt line to return, and how much (Quantity) - Product/
/// Warehouse/Lot/Batch are resolved server-side from the referenced receipt line, never re-entered.</summary>
public sealed record CreatePurchaseReturnLineInput(Guid SourceGoodsReceiptLineId, decimal Quantity, string? Remark);

public sealed record CreatePurchaseReturnCommand(
    Guid GoodsReceiptId, string ReturnReason, DateOnly ReturnDate, string? Remark,
    IReadOnlyCollection<CreatePurchaseReturnLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseReturn";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePurchaseReturnCommandValidator : AbstractValidator<CreatePurchaseReturnCommand>
{
    public CreatePurchaseReturnCommandValidator()
    {
        RuleFor(x => x.GoodsReceiptId).NotEmpty();
        RuleFor(x => x.ReturnReason).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.SourceGoodsReceiptLineId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

/// <summary>
/// The source GoodsReceipt must exist, belong to the same Company, and be Received. SupplierId is resolved
/// by loading the Goods Receipt's own PurchaseOrderId and reading that Purchase Order's SupplierId - a
/// two-hop, same-module read, never a third independent input. Every requested line's
/// SourceGoodsReceiptLineId must belong to that receipt, and Quantity must not exceed its remaining
/// returnable quantity (see docs/specifications/usecases/purchase/PurchaseReturn.md's "Partial Return,
/// Multiple Returns, and Remaining Returnable Quantity" section).
/// </summary>
public sealed class CreatePurchaseReturnCommandHandler(
    IPurchaseReturnRepository purchaseReturnRepository,
    IGoodsReceiptRepository goodsReceiptRepository,
    IPurchaseOrderRepository purchaseOrderRepository,
    IPurchaseReturnSearchReadStore purchaseReturnSearchReadStore,
    IPurchaseReturnNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePurchaseReturnCommand, Guid>
{
    public async Task<Guid> Handle(CreatePurchaseReturnCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Purchase Return.");

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);

        if (receipt.Status != GoodsReceiptStatus.Received)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_SOURCE_RECEIPT_NOT_RECEIVED", "Only a Received Goods Receipt can be returned against.");
        }

        var purchaseOrder = await purchaseOrderRepository.GetByIdAsync(receipt.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", receipt.PurchaseOrderId);

        var receiptLinesById = receipt.Lines.ToDictionary(l => l.Id);

        foreach (var line in request.Lines)
        {
            if (!receiptLinesById.ContainsKey(line.SourceGoodsReceiptLineId))
            {
                throw new BusinessRuleViolationException("PURCHASE_RETURN_LINE_NOT_ON_SOURCE_RECEIPT", $"Goods Receipt line '{line.SourceGoodsReceiptLineId}' is not on the referenced receipt.");
            }
        }

        var requestedLineIds = request.Lines.Select(l => l.SourceGoodsReceiptLineId).ToArray();
        var returnedByLineId = await purchaseReturnSearchReadStore.GetReturnedQuantityAsync(requestedLineIds, cancellationToken);

        var lines = new List<PurchaseReturnLineInput>();
        foreach (var line in request.Lines)
        {
            var receiptLine = receiptLinesById[line.SourceGoodsReceiptLineId];
            var alreadyReturned = returnedByLineId.GetValueOrDefault(line.SourceGoodsReceiptLineId, 0m);
            var remaining = receiptLine.Quantity - alreadyReturned;

            if (line.Quantity > remaining)
            {
                throw new BusinessRuleViolationException("PURCHASE_RETURN_QUANTITY_EXCEEDS_REMAINING", $"Return quantity for Goods Receipt line '{line.SourceGoodsReceiptLineId}' exceeds its remaining returnable quantity of {remaining}.");
            }

            lines.Add(new PurchaseReturnLineInput(
                receiptLine.Id, receiptLine.ProductId, receiptLine.WarehouseId, line.Quantity, receiptLine.LotNumber,
                receiptLine.BatchNumber, line.Remark));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var purchaseReturn = PurchaseReturnAggregate.Create(
            currentUser.TenantId, companyId, code, receipt.Id, purchaseOrder.Id, purchaseOrder.SupplierId,
            request.ReturnReason, request.ReturnDate, request.Remark, lines, currentUser.UserId);

        purchaseReturnRepository.Add(purchaseReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return purchaseReturn.Id;
    }
}
