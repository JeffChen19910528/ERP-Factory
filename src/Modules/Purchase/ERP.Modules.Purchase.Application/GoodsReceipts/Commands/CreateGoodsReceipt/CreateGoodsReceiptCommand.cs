using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.SearchGoodsReceipts;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using GoodsReceiptAggregate = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;
using GoodsReceiptLineInput = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceiptLineInput;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using PurchaseOrderStatus = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderStatus;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CreateGoodsReceipt;

/// <summary>One requested line: which Purchase Order line to receive against, the selected Warehouse, how
/// much (Quantity), and Lot/Batch/Serial - ProductId is resolved server-side from the referenced order
/// line, never re-entered.</summary>
public sealed record CreateGoodsReceiptLineInput(
    Guid SourcePurchaseOrderLineId, Guid WarehouseId, decimal Quantity, string? LotNumber, string? BatchNumber,
    IReadOnlyCollection<string>? SerialNumbers, string? Remark);

public sealed record CreateGoodsReceiptCommand(
    Guid PurchaseOrderId, Guid ReceiverId, string ReceiverName, DateOnly ReceiptDate, string? Remark,
    IReadOnlyCollection<CreateGoodsReceiptLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "GoodsReceipt";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateGoodsReceiptCommandValidator : AbstractValidator<CreateGoodsReceiptCommand>
{
    public CreateGoodsReceiptCommandValidator()
    {
        RuleFor(x => x.PurchaseOrderId).NotEmpty();
        RuleFor(x => x.ReceiverId).NotEmpty();
        RuleFor(x => x.ReceiverName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.SourcePurchaseOrderLineId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

/// <summary>
/// The source PurchaseOrder must exist, belong to the same Company, and be Approved. Every requested
/// line's SourcePurchaseOrderLineId must belong to that order, and Quantity must not exceed its remaining
/// quantity (Partial Receipt / Multiple Receipts - see
/// docs/specifications/usecases/purchase/GoodsReceipt.md's "Partial Receipt, Multiple Receipts, and
/// Remaining Quantity" section). Both cross-aggregate rules live here (Application layer), not inside
/// GoodsReceipt.Create.
/// </summary>
public sealed class CreateGoodsReceiptCommandHandler(
    IGoodsReceiptRepository goodsReceiptRepository,
    IPurchaseOrderRepository purchaseOrderRepository,
    IGoodsReceiptSearchReadStore goodsReceiptSearchReadStore,
    IWarehouseValidationService warehouseValidationService,
    IGoodsReceiptNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateGoodsReceiptCommand, Guid>
{
    public async Task<Guid> Handle(CreateGoodsReceiptCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Goods Receipt.");

        var order = await purchaseOrderRepository.GetByIdAsync(request.PurchaseOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseOrder", request.PurchaseOrderId);

        order.EnsureBelongsToCompany(companyId);

        if (order.Status != PurchaseOrderStatus.Approved)
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_SOURCE_ORDER_NOT_APPROVED", "Only an Approved Purchase Order can be received against.");
        }

        var orderLinesById = order.Lines.ToDictionary(l => l.Id);

        foreach (var line in request.Lines)
        {
            if (!orderLinesById.ContainsKey(line.SourcePurchaseOrderLineId))
            {
                throw new BusinessRuleViolationException("GOODS_RECEIPT_LINE_NOT_ON_SOURCE_ORDER", $"Purchase Order line '{line.SourcePurchaseOrderLineId}' is not on the referenced order.");
            }

            var warehouse = await warehouseValidationService.GetAsync(line.WarehouseId, cancellationToken);
            if (!warehouse.Exists)
            {
                throw new DomainException("WAREHOUSE_NOT_FOUND", $"The referenced Warehouse '{line.WarehouseId}' does not exist.");
            }

            if (!warehouse.IsActive)
            {
                throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", $"Warehouse '{line.WarehouseId}' must be Active.");
            }
        }

        var requestedLineIds = request.Lines.Select(l => l.SourcePurchaseOrderLineId).ToArray();
        var receivedByLineId = await goodsReceiptSearchReadStore.GetReceivedQuantityAsync(requestedLineIds, cancellationToken);

        var lines = new List<GoodsReceiptLineInput>();
        foreach (var line in request.Lines)
        {
            var orderLine = orderLinesById[line.SourcePurchaseOrderLineId];
            var alreadyReceived = receivedByLineId.GetValueOrDefault(line.SourcePurchaseOrderLineId, 0m);
            var remaining = orderLine.Quantity - alreadyReceived;

            if (line.Quantity > remaining)
            {
                throw new BusinessRuleViolationException("GOODS_RECEIPT_QUANTITY_EXCEEDS_REMAINING", $"Received quantity for Purchase Order line '{line.SourcePurchaseOrderLineId}' exceeds its remaining quantity of {remaining}.");
            }

            lines.Add(new GoodsReceiptLineInput(
                orderLine.Id, orderLine.ProductId, line.WarehouseId, line.Quantity, line.LotNumber, line.BatchNumber,
                line.SerialNumbers, line.Remark));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var receipt = GoodsReceiptAggregate.Create(
            currentUser.TenantId, companyId, code, order.Id, request.ReceiverId, request.ReceiverName, request.ReceiptDate,
            request.Remark, lines, currentUser.UserId);

        goodsReceiptRepository.Add(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return receipt.Id;
    }
}
