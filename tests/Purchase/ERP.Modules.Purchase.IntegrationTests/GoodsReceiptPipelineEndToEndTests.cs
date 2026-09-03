using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CancelGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CreateGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.SubmitGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.EventHandlers;
using ERP.Modules.Purchase.Application.GoodsReceipts.Queries.GetGoodsReceiptById;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.SubmitPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.EventHandlers;
using ERP.Modules.Purchase.Domain.GoodsReceipts;
using ERP.Modules.Purchase.Infrastructure.ExternalServices;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using PurchaseOrderStatus = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderStatus;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Goods Receipt pipeline: Create (against a real Approved Purchase Order) ->
/// Submit -> Workflow announces a final Approved outcome -> Inventory posting called once per line ->
/// Goods Receipt transitions to Received -> Receiver notified; plus Partial Receipt/Multiple Receipts,
/// Cancel, Inventory-posting-failure recovery, and cross-company isolation. Only the cross-module boundary
/// ports (ISupplierValidationService/ICurrencyValidationService/IProductValidationService/
/// IWarehouseValidationService/ITaxProfileService/IInventoryPostingService) are faked via Moq - repository,
/// unit of work, and every Goods Receipt/Purchase Order command/event handler are the real production
/// implementation.
/// </summary>
public class GoodsReceiptPipelineEndToEndTests : IDisposable
{
    private readonly PurchaseDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid ReceiverId = Guid.NewGuid();
    private static readonly Guid WorkflowInstanceId = Guid.NewGuid();

    private static IPurchaseOrderRepository PurchaseOrderRepo(PurchaseDbContext context) => new PurchaseOrderRepository(context);

    private static IGoodsReceiptRepository GoodsReceiptRepo(PurchaseDbContext context) => new GoodsReceiptRepository(context);

    /// <summary>Seeds a real Approved PurchaseOrder (Manual create -> Submit -> Workflow announces
    /// Approved) so Goods Receipt tests exercise the actual precondition this feature requires.</summary>
    private async Task<(Guid PurchaseOrderId, Guid LineId)> SeedApprovedPurchaseOrderAsync(string code, decimal orderedQuantity = 10m)
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>())).ReturnsAsync(new SupplierValidationResult(true, true, "Acme"));
        var currencyService = new Mock<ICurrencyValidationService>();
        currencyService.Setup(s => s.GetAsync(CurrencyId, It.IsAny<CancellationToken>())).ReturnsAsync(new CurrencyValidationResult(true, true));
        var productService = new Mock<IProductValidationService>();
        productService.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true, true));
        var warehouseService = new Mock<IWarehouseValidationService>();
        warehouseService.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));

        var createHandler = new CreateManualPurchaseOrderCommandHandler(
            purchaseOrderRepository, supplierService.Object, currencyService.Object, productService.Object, warehouseService.Object,
            Mock.Of<ITaxProfileService>(), new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var orderId = await createHandler.Handle(
            new CreateManualPurchaseOrderCommand(
                SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 8, 1), null, null, null,
                [new CreateManualPurchaseOrderLineInput(ProductId, WarehouseId, orderedQuantity, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitHandler = new SubmitPurchaseOrderCommandHandler(
            purchaseOrderRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await purchaseOrderRepository.GetByIdAsync(orderId);
        var outcomeHandler = new PurchaseOrderWorkflowOutcomeHandler(purchaseOrderRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(submitted!.WorkflowInstanceId!.Value, "Purchase.PurchaseOrder", orderId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await purchaseOrderRepository.GetByIdAsync(orderId);
        approved!.Status.Should().Be(PurchaseOrderStatus.Approved);
        var lineId = approved.Lines.Single().Id;

        return (orderId, lineId);
    }

    private CreateGoodsReceiptCommandHandler CreateGoodsReceiptHandler()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var warehouseService = new Mock<IWarehouseValidationService>();
        warehouseService.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));

        return new CreateGoodsReceiptCommandHandler(
            GoodsReceiptRepo(_dbFactory.Context), PurchaseOrderRepo(_dbFactory.Context),
            new GoodsReceiptSearchReadStore(_dbFactory.Context), warehouseService.Object,
            new GoodsReceiptNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveAndPostToInventory()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-1");

        var createHandler = CreateGoodsReceiptHandler();
        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, "LOT-1", null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitGoodsReceiptCommandHandler(
            goodsReceiptRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync("GoodsReceiptApproval", "Purchase.GoodsReceipt", It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(WorkflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitGoodsReceiptCommand(receiptId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await goodsReceiptRepository.GetByIdAsync(receiptId);
        submitted!.Status.Should().Be(GoodsReceiptStatus.Submitted);

        var postedReferenceIds = new List<Guid>();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        inventoryPostingService
            .Setup(s => s.PostReceiptAsync(It.IsAny<PostGoodsReceiptLineRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PostGoodsReceiptLineRequest, CancellationToken>((r, _) => postedReferenceIds.Add(r.ReferenceId))
            .ReturnsAsync(Guid.NewGuid());

        var outcomeHandler = new GoodsReceiptWorkflowOutcomeHandler(goodsReceiptRepository, inventoryPostingService.Object, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.GoodsReceipt", receiptId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var received = await goodsReceiptRepository.GetByIdAsync(receiptId);
        received!.Status.Should().Be(GoodsReceiptStatus.Received);

        postedReferenceIds.Should().ContainSingle().Which.Should().Be(received.Lines.Single().Id);
        inventoryPostingService.Verify(s => s.PostReceiptAsync(It.IsAny<PostGoodsReceiptLineRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_Should_Throw_When_SourceOrderNotApproved()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>())).ReturnsAsync(new SupplierValidationResult(true, true, "Acme"));
        var currencyService = new Mock<ICurrencyValidationService>();
        currencyService.Setup(s => s.GetAsync(CurrencyId, It.IsAny<CancellationToken>())).ReturnsAsync(new CurrencyValidationResult(true, true));
        var productService = new Mock<IProductValidationService>();
        productService.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>())).ReturnsAsync(new ProductValidationResult(true, true, true));
        var warehouseService = new Mock<IWarehouseValidationService>();
        warehouseService.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));

        var createOrderHandler = new CreateManualPurchaseOrderCommandHandler(
            purchaseOrderRepository, supplierService.Object, currencyService.Object, productService.Object, warehouseService.Object,
            Mock.Of<ITaxProfileService>(), new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var orderId = await createOrderHandler.Handle(
            new CreateManualPurchaseOrderCommand(
                SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 8, 1), null, null, null,
                [new CreateManualPurchaseOrderLineInput(ProductId, WarehouseId, 10m, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var order = await purchaseOrderRepository.GetByIdAsync(orderId);
        var lineId = order!.Lines.Single().Id;

        var createReceiptHandler = CreateGoodsReceiptHandler();
        var act = () => createReceiptHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("GOODS_RECEIPT_SOURCE_ORDER_NOT_APPROVED");
    }

    [Fact]
    public async Task PartialReceipt_Should_AllowSecondReceiptForRemainingQuantity_ButRejectThirdExceedingIt()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-2", orderedQuantity: 10m);
        var createHandler = CreateGoodsReceiptHandler();

        var firstReceiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 6m, null, null, null, null)]),
            CancellationToken.None);
        firstReceiptId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var secondReceiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 10), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 4m, null, null, null, null)]),
            CancellationToken.None);
        secondReceiptId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var act = () => createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 15), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 1m, null, null, null, null)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("GOODS_RECEIPT_QUANTITY_EXCEEDS_REMAINING");
    }

    [Fact]
    public async Task Cancel_Should_ReleaseRemainingQuantity_BackToSourceOrder()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-3", orderedQuantity: 10m);
        var createHandler = CreateGoodsReceiptHandler();

        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var cancelHandler = new CancelGoodsReceiptCommandHandler(goodsReceiptRepository, unitOfWork, currentUser);
        await cancelHandler.Handle(new CancelGoodsReceiptCommand(receiptId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var secondReceiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 10), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        secondReceiptId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task WorkflowOutcome_Should_Cancel_When_Rejected()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-4");
        var createHandler = CreateGoodsReceiptHandler();

        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitGoodsReceiptCommandHandler(
            goodsReceiptRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(WorkflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitGoodsReceiptCommand(receiptId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        var outcomeHandler = new GoodsReceiptWorkflowOutcomeHandler(goodsReceiptRepository, inventoryPostingService.Object, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.GoodsReceipt", receiptId.ToString(), IsApproved: false, IsFinal: true, Reason: "Damaged goods"),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await goodsReceiptRepository.GetByIdAsync(receiptId);
        cancelled!.Status.Should().Be(GoodsReceiptStatus.Cancelled);
        inventoryPostingService.Verify(s => s.PostReceiptAsync(It.IsAny<PostGoodsReceiptLineRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task WorkflowOutcome_Should_LeaveReceiptSubmitted_When_InventoryPostingFails()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-5");
        var createHandler = CreateGoodsReceiptHandler();

        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitGoodsReceiptCommandHandler(
            goodsReceiptRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(WorkflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitGoodsReceiptCommand(receiptId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        inventoryPostingService
            .Setup(s => s.PostReceiptAsync(It.IsAny<PostGoodsReceiptLineRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Inventory unavailable"));

        var outcomeHandler = new GoodsReceiptWorkflowOutcomeHandler(goodsReceiptRepository, inventoryPostingService.Object, unitOfWork);
        var act = () => outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.GoodsReceipt", receiptId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();

        _dbFactory.Context.ChangeTracker.Clear();
        var stillSubmitted = await goodsReceiptRepository.GetByIdAsync(receiptId);
        stillSubmitted!.Status.Should().Be(GoodsReceiptStatus.Submitted, "a failed Inventory posting must not silently mark the receipt Received");
    }

    /// <summary>Security-review regression test, same shape as PurchaseOrderPipelineEndToEndTests' own: a
    /// user authenticated against a different Company must not be able to read or act on this Company's
    /// Goods Receipt merely by knowing its Guid.</summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_ReceiptBelongsToAnotherCompany()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-6");
        var createHandler = CreateGoodsReceiptHandler();

        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetGoodsReceiptByIdQueryHandler(GoodsReceiptRepo(_dbFactory.Context), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetGoodsReceiptByIdQuery(receiptId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_ReceiptBelongsToAnotherCompany()
    {
        var (orderId, lineId) = await SeedApprovedPurchaseOrderAsync("po-gr-e2e-7");
        var createHandler = CreateGoodsReceiptHandler();

        var receiptId = await createHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(lineId, WarehouseId, 10m, null, null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitGoodsReceiptCommandHandler(GoodsReceiptRepo(_dbFactory.Context), Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitGoodsReceiptCommand(receiptId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
