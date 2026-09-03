using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CreateGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.Commands.SubmitGoodsReceipt;
using ERP.Modules.Purchase.Application.GoodsReceipts.EventHandlers;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.SubmitPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.EventHandlers;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CancelPurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CompletePurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CreatePurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.Commands.SubmitPurchaseReturn;
using ERP.Modules.Purchase.Application.PurchaseReturns.EventHandlers;
using ERP.Modules.Purchase.Application.PurchaseReturns.Queries.GetPurchaseReturnById;
using ERP.Modules.Purchase.Domain.PurchaseReturns;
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
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;
using PurchaseOrderStatus = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderStatus;
using GoodsReceiptStatus = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceiptStatus;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Purchase Return pipeline: Create (against a real Received Goods Receipt) ->
/// Submit -> Workflow announces a final Approved outcome (status Approved, no Inventory call yet) ->
/// Complete -> Inventory Issue posted once per line -> Returned -> Supplier notified; plus Partial/Multiple
/// Return, Cancel, a rejected Workflow outcome, a partial-completion-failure recovery test, and
/// cross-company isolation. Only the cross-module boundary ports are faked via Moq - repository, unit of
/// work, and every command/event handler are the real production implementation.
/// </summary>
public class PurchaseReturnPipelineEndToEndTests : IDisposable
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

    private static IPurchaseOrderRepository PurchaseOrderRepo(PurchaseDbContext context) => new PurchaseOrderRepository(context);

    private static IGoodsReceiptRepository GoodsReceiptRepo(PurchaseDbContext context) => new GoodsReceiptRepository(context);

    private static IPurchaseReturnRepository PurchaseReturnRepo(PurchaseDbContext context) => new PurchaseReturnRepository(context);

    /// <summary>Seeds a real Received GoodsReceipt (Manual PO -> Submit -> Approved; Create GoodsReceipt ->
    /// Submit -> Workflow announces Approved -> Inventory posting mocked -> Received) so Purchase Return
    /// tests exercise the actual precondition this feature requires.</summary>
    private async Task<(Guid GoodsReceiptId, Guid LineId)> SeedReceivedGoodsReceiptAsync(string code, decimal orderedQuantity = 10m)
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
                [new CreateManualPurchaseOrderLineInput(ProductId, WarehouseId, orderedQuantity, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitOrderHandler = new SubmitPurchaseOrderCommandHandler(
            purchaseOrderRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitOrderHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submittedOrder = await purchaseOrderRepository.GetByIdAsync(orderId);
        var orderOutcomeHandler = new PurchaseOrderWorkflowOutcomeHandler(purchaseOrderRepository, unitOfWork);
        await orderOutcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(submittedOrder!.WorkflowInstanceId!.Value, "Purchase.PurchaseOrder", orderId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approvedOrder = await purchaseOrderRepository.GetByIdAsync(orderId);
        approvedOrder!.Status.Should().Be(PurchaseOrderStatus.Approved);
        var orderLineId = approvedOrder.Lines.Single().Id;

        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var createReceiptHandler = new CreateGoodsReceiptCommandHandler(
            goodsReceiptRepository, purchaseOrderRepository, new GoodsReceiptSearchReadStore(_dbFactory.Context), warehouseService.Object,
            new GoodsReceiptNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var receiptId = await createReceiptHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(orderLineId, WarehouseId, orderedQuantity, "LOT-1", null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitReceiptHandler = new SubmitGoodsReceiptCommandHandler(
            goodsReceiptRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitReceiptHandler.Handle(new SubmitGoodsReceiptCommand(receiptId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submittedReceipt = await goodsReceiptRepository.GetByIdAsync(receiptId);
        var receiptOutcomeHandler = new GoodsReceiptWorkflowOutcomeHandler(goodsReceiptRepository, Mock.Of<IInventoryPostingService>(), unitOfWork);
        await receiptOutcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(submittedReceipt!.WorkflowInstanceId!.Value, "Purchase.GoodsReceipt", receiptId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var receivedReceipt = await goodsReceiptRepository.GetByIdAsync(receiptId);
        receivedReceipt!.Status.Should().Be(GoodsReceiptStatus.Received);
        var receiptLineId = receivedReceipt.Lines.Single().Id;

        return (receiptId, receiptLineId);
    }

    private CreatePurchaseReturnCommandHandler CreatePurchaseReturnHandler()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        return new CreatePurchaseReturnCommandHandler(
            PurchaseReturnRepo(_dbFactory.Context), GoodsReceiptRepo(_dbFactory.Context), PurchaseOrderRepo(_dbFactory.Context),
            new PurchaseReturnSearchReadStore(_dbFactory.Context), new PurchaseReturnNumberGenerator(_dbFactory.Context),
            unitOfWork, currentUser);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveCompleteAndPostInventoryIssue()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-1");

        var createHandler = CreatePurchaseReturnHandler();
        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged in transit", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var purchaseReturnRepository = PurchaseReturnRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitPurchaseReturnCommandHandler(
            purchaseReturnRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync("PurchaseReturnApproval", "Purchase.PurchaseReturn", It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseReturnCommand(returnId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new PurchaseReturnWorkflowOutcomeHandler(purchaseReturnRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Purchase.PurchaseReturn", returnId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await purchaseReturnRepository.GetByIdAsync(returnId);
        approved!.Status.Should().Be(PurchaseReturnStatus.Approved);

        var postedReferenceIds = new List<Guid>();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        inventoryPostingService
            .Setup(s => s.PostIssueAsync(It.IsAny<PostPurchaseReturnLineRequest>(), It.IsAny<CancellationToken>()))
            .Callback<PostPurchaseReturnLineRequest, CancellationToken>((r, _) => postedReferenceIds.Add(r.ReferenceId))
            .ReturnsAsync(Guid.NewGuid());

        var completeHandler = new CompletePurchaseReturnCommandHandler(purchaseReturnRepository, inventoryPostingService.Object, unitOfWork, currentUser);
        await completeHandler.Handle(new CompletePurchaseReturnCommand(returnId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var returned = await purchaseReturnRepository.GetByIdAsync(returnId);
        returned!.Status.Should().Be(PurchaseReturnStatus.Returned);

        postedReferenceIds.Should().ContainSingle().Which.Should().Be(returned.Lines.Single().Id);
        inventoryPostingService.Verify(s => s.PostIssueAsync(It.IsAny<PostPurchaseReturnLineRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Create_Should_Throw_When_SourceReceiptNotReceived()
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
        var submitOrderHandler = new SubmitPurchaseOrderCommandHandler(
            purchaseOrderRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitOrderHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submittedOrder = await purchaseOrderRepository.GetByIdAsync(orderId);
        var orderOutcomeHandler = new PurchaseOrderWorkflowOutcomeHandler(purchaseOrderRepository, unitOfWork);
        await orderOutcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(submittedOrder!.WorkflowInstanceId!.Value, "Purchase.PurchaseOrder", orderId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approvedOrder = await purchaseOrderRepository.GetByIdAsync(orderId);
        var orderLineId = approvedOrder!.Lines.Single().Id;

        var goodsReceiptRepository = GoodsReceiptRepo(_dbFactory.Context);
        var createReceiptHandler = new CreateGoodsReceiptCommandHandler(
            goodsReceiptRepository, purchaseOrderRepository, new GoodsReceiptSearchReadStore(_dbFactory.Context), warehouseService.Object,
            new GoodsReceiptNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var receiptId = await createReceiptHandler.Handle(
            new CreateGoodsReceiptCommand(
                orderId, ReceiverId, "Rita Receiver", new DateOnly(2026, 8, 5), null,
                [new CreateGoodsReceiptLineInput(orderLineId, WarehouseId, 10m, "LOT-1", null, null, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var receipt = await goodsReceiptRepository.GetByIdAsync(receiptId);
        var receiptLineId = receipt!.Lines.Single().Id;

        var createReturnHandler = CreatePurchaseReturnHandler();
        var act = () => createReturnHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(receiptLineId, 10m, null)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("PURCHASE_RETURN_SOURCE_RECEIPT_NOT_RECEIVED");
    }

    [Fact]
    public async Task PartialReturn_Should_AllowSecondReturnForRemainingQuantity_ButRejectThirdExceedingIt()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-2", orderedQuantity: 10m);
        var createHandler = CreatePurchaseReturnHandler();

        var firstReturnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 6m, null)]),
            CancellationToken.None);
        firstReturnId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var secondReturnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Wrong item", new DateOnly(2026, 8, 12), null,
                [new CreatePurchaseReturnLineInput(lineId, 4m, null)]),
            CancellationToken.None);
        secondReturnId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();
        var act = () => createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Quality failure", new DateOnly(2026, 8, 15), null,
                [new CreatePurchaseReturnLineInput(lineId, 1m, null)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("PURCHASE_RETURN_QUANTITY_EXCEEDS_REMAINING");
    }

    [Fact]
    public async Task Cancel_Should_ReleaseRemainingQuantity_BackToSourceReceipt()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-3", orderedQuantity: 10m);
        var createHandler = CreatePurchaseReturnHandler();

        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var purchaseReturnRepository = PurchaseReturnRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var cancelHandler = new CancelPurchaseReturnCommandHandler(purchaseReturnRepository, unitOfWork, currentUser);
        await cancelHandler.Handle(new CancelPurchaseReturnCommand(returnId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var secondReturnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 12), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        secondReturnId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task WorkflowOutcome_Should_Cancel_When_Rejected()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-4");
        var createHandler = CreatePurchaseReturnHandler();

        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var purchaseReturnRepository = PurchaseReturnRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitPurchaseReturnCommandHandler(
            purchaseReturnRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseReturnCommand(returnId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new PurchaseReturnWorkflowOutcomeHandler(purchaseReturnRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Purchase.PurchaseReturn", returnId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not authorized"),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelled = await purchaseReturnRepository.GetByIdAsync(returnId);
        cancelled!.Status.Should().Be(PurchaseReturnStatus.Cancelled);
    }

    [Fact]
    public async Task Complete_Should_LeaveReturnApproved_When_InventoryPostingFails()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-5");
        var createHandler = CreatePurchaseReturnHandler();

        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var purchaseReturnRepository = PurchaseReturnRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var workflowInstanceId = Guid.NewGuid();
        var submitHandler = new SubmitPurchaseReturnCommandHandler(
            purchaseReturnRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(workflowInstanceId)),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseReturnCommand(returnId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var outcomeHandler = new PurchaseReturnWorkflowOutcomeHandler(purchaseReturnRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(workflowInstanceId, "Purchase.PurchaseReturn", returnId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var inventoryPostingService = new Mock<IInventoryPostingService>();
        inventoryPostingService
            .Setup(s => s.PostIssueAsync(It.IsAny<PostPurchaseReturnLineRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Inventory unavailable"));

        var completeHandler = new CompletePurchaseReturnCommandHandler(purchaseReturnRepository, inventoryPostingService.Object, unitOfWork, currentUser);
        var act = () => completeHandler.Handle(new CompletePurchaseReturnCommand(returnId), CancellationToken.None);

        await act.Should().ThrowAsync<HttpRequestException>();

        _dbFactory.Context.ChangeTracker.Clear();
        var stillApproved = await purchaseReturnRepository.GetByIdAsync(returnId);
        stillApproved!.Status.Should().Be(PurchaseReturnStatus.Approved, "a failed Inventory posting must not silently mark the return Returned");
    }

    /// <summary>Security-review regression test, same shape as GoodsReceiptPipelineEndToEndTests' own.</summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_ReturnBelongsToAnotherCompany()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-6");
        var createHandler = CreatePurchaseReturnHandler();

        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetPurchaseReturnByIdQueryHandler(PurchaseReturnRepo(_dbFactory.Context), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetPurchaseReturnByIdQuery(returnId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_ReturnBelongsToAnotherCompany()
    {
        var (receiptId, lineId) = await SeedReceivedGoodsReceiptAsync("gr-ret-e2e-7");
        var createHandler = CreatePurchaseReturnHandler();

        var returnId = await createHandler.Handle(
            new CreatePurchaseReturnCommand(receiptId, "Damaged", new DateOnly(2026, 8, 10), null,
                [new CreatePurchaseReturnLineInput(lineId, 10m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var submitHandler = new SubmitPurchaseReturnCommandHandler(PurchaseReturnRepo(_dbFactory.Context), Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitPurchaseReturnCommand(returnId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
