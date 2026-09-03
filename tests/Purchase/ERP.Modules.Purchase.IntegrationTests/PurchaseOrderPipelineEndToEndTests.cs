using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CancelPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreatePurchaseOrderFromSupplierQuotation;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.RevisePurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.Commands.SubmitPurchaseOrder;
using ERP.Modules.Purchase.Application.PurchaseOrders.EventHandlers;
using ERP.Modules.Purchase.Application.PurchaseOrders.Queries.GetPurchaseOrderById;
using ERP.Modules.Purchase.Application.PurchaseOrders.Services;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CreateSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.SubmitSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.EventHandlers;
using ERP.Modules.Purchase.Domain.PurchaseOrders;
using ERP.Modules.Purchase.Domain.Rfqs;
using ERP.Modules.Purchase.Infrastructure.ExternalServices;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Purchase Order pipeline: Create-from-Supplier-Quotation -> Submit -> Workflow
/// announces a final Approved outcome -> Buyer notified; plus Manual Create, Partial Order (two Purchase
/// Orders against one Supplier Quotation line), Revision, and cross-company isolation regression tests. Only
/// the cross-module boundary ports (ICurrencyValidationService/ITaxProfileService/ISupplierValidationService/
/// IWarehouseValidationService/IProductValidationService) are faked via Moq - repository, unit of work, read
/// store, and every Purchase Order command/event handler are the real production implementation, mirroring
/// SupplierQuotationPipelineEndToEndTests' own approach.
/// </summary>
public class PurchaseOrderPipelineEndToEndTests : IDisposable
{
    private readonly PurchaseDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid WorkflowInstanceId = Guid.NewGuid();

    private static IRfqRepository RfqRepo(PurchaseDbContext context) => new RfqRepository(context);

    private static ISupplierQuotationRepository SupplierQuotationRepo(PurchaseDbContext context) => new SupplierQuotationRepository(context);

    private static IPurchaseOrderRepository PurchaseOrderRepo(PurchaseDbContext context) => new PurchaseOrderRepository(context);

    private static Mock<ICurrencyValidationService> ActiveCurrencyMock()
    {
        var mock = new Mock<ICurrencyValidationService>();
        mock.Setup(s => s.GetAsync(CurrencyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CurrencyValidationResult(Exists: true, IsActive: true));
        return mock;
    }

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WarehouseValidationResult(Exists: true, IsActive: true));
        return mock;
    }

    /// <summary>Seeds a real Accepted SupplierQuotation (RFQ -> invite -> Send -> Create Supplier Quotation
    /// -> Submit -> Workflow announces Approved) so from-quotation Purchase Order tests exercise the actual
    /// precondition this feature requires, not a stub.</summary>
    private async Task<(Guid SupplierQuotationId, Guid LineId, Guid ProductId)> SeedAcceptedSupplierQuotationAsync(string rfqCode, decimal quotedQuantity = 10m)
    {
        var productId = Guid.NewGuid();
        var rfq = RfqAggregate.Create(
            TenantId, CompanyId, rfqCode, new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null,
            [Guid.NewGuid()], [new RfqLineInput(productId, "Widgets", quotedQuantity, WarehouseId)], ActorId);
        rfq.InviteSupplier(SupplierId, DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);
        RfqRepo(_dbFactory.Context).Add(rfq);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);

        var createSqHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new global::ERP.Modules.Purchase.Infrastructure.ExternalServices.SupplierQuotationNumberGenerator(_dbFactory.Context),
            unitOfWork, currentUser);

        var quotationId = await createSqHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfq.Id, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, "FOB", "Net 30", null,
                [new CreateSupplierQuotationLineInput(productId, quotedQuantity, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitSqHandler = new SubmitSupplierQuotationCommandHandler(
            supplierQuotationRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitSqHandler.Handle(new SubmitSupplierQuotationCommand(quotationId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await supplierQuotationRepository.GetByIdAsync(quotationId);
        var sqOutcomeHandler = new SupplierQuotationWorkflowOutcomeHandler(supplierQuotationRepository, unitOfWork);
        await sqOutcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(submitted!.WorkflowInstanceId!.Value, "Purchase.SupplierQuotation", quotationId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var accepted = await supplierQuotationRepository.GetByIdAsync(quotationId);
        var lineId = accepted!.Lines.Single().Id;

        return (quotationId, lineId, productId);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateFromQuotationSubmitApproveAndNotifyBuyer()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-1");

        var publishedNotifications = new List<INotification>();
        var publisherMock = new Mock<IPublisher>();
        publisherMock
            .Setup(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Callback<INotification, CancellationToken>((n, _) => publishedNotifications.Add(n))
            .Returns(Task.CompletedTask);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var readStore = new PurchaseOrderSearchReadStore(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Bob Buyer");
        var numberGenerator = new PurchaseOrderNumberGenerator(_dbFactory.Context);

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, supplierQuotationRepository, readStore, ActiveWarehouseMock().Object, numberGenerator, unitOfWork, currentUser);

        var lines = new[] { new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m) };
        var orderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(quotationId, new DateOnly(2026, 2, 15), null, null, null, lines),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var workflowService = new Mock<IWorkflowService>();
        workflowService.Setup(s => s.StartApprovalAsync("PurchaseOrderApproval", "Purchase.PurchaseOrder", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorkflowInstanceId);

        var submitHandler = new SubmitPurchaseOrderCommandHandler(purchaseOrderRepository, workflowService.Object, unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await purchaseOrderRepository.GetByIdAsync(orderId);
        submitted!.Status.Should().Be(PurchaseOrderStatus.Submitted);
        submitted.WorkflowInstanceId.Should().Be(WorkflowInstanceId);

        publishedNotifications.Clear();
        var outcomeHandler = new PurchaseOrderWorkflowOutcomeHandler(purchaseOrderRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.PurchaseOrder", orderId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await purchaseOrderRepository.GetByIdAsync(orderId);
        approved!.Status.Should().Be(PurchaseOrderStatus.Approved);

        var approvedDomainEvent = publishedNotifications
            .OfType<DomainEventNotification<ERP.Modules.Purchase.Domain.PurchaseOrders.Events.PurchaseOrderApproved>>()
            .Should().ContainSingle().Subject;

        var notificationPublisher = new Mock<IPublisher>();
        NotificationRequested? captured = null;
        notificationPublisher
            .Setup(p => p.Publish(It.IsAny<NotificationRequested>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((n, _) => captured = (NotificationRequested)n)
            .Returns(Task.CompletedTask);

        var notificationHandler = new PurchaseOrderApprovedNotificationHandler(notificationPublisher.Object);
        await notificationHandler.Handle(approvedDomainEvent, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Recipient.Should().Be("Bob Buyer");
    }

    [Fact]
    public async Task Create_Should_Throw_When_SourceQuotationNotAccepted()
    {
        var productId = Guid.NewGuid();
        var rfq = RfqAggregate.Create(
            TenantId, CompanyId, "rfq-po-e2e-2", new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null,
            [Guid.NewGuid()], [new RfqLineInput(productId, "Widgets", 10m, WarehouseId)], ActorId);
        rfq.InviteSupplier(SupplierId, DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);
        RfqRepo(_dbFactory.Context).Add(rfq);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);

        var createSqHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new global::ERP.Modules.Purchase.Infrastructure.ExternalServices.SupplierQuotationNumberGenerator(_dbFactory.Context),
            unitOfWork, currentUser);

        var quotationId = await createSqHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfq.Id, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var quotation = await supplierQuotationRepository.GetByIdAsync(quotationId);
        var lineId = quotation!.Lines.Single().Id;

        var readStore = new PurchaseOrderSearchReadStore(_dbFactory.Context);
        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            PurchaseOrderRepo(_dbFactory.Context), supplierQuotationRepository, readStore, ActiveWarehouseMock().Object,
            new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var lines = new[] { new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m) };
        var act = () => createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(quotationId, new DateOnly(2026, 2, 15), null, null, null, lines),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("PURCHASE_ORDER_SOURCE_QUOTATION_NOT_ACCEPTED");
    }

    [Fact]
    public async Task PartialOrder_Should_AllowSecondOrderForRemainingOutstandingQuantity_ButRejectThirdExceedingIt()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-3", quotedQuantity: 10m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var readStore = new PurchaseOrderSearchReadStore(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Bob Buyer");
        var numberGenerator = new PurchaseOrderNumberGenerator(_dbFactory.Context);

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, supplierQuotationRepository, readStore, ActiveWarehouseMock().Object, numberGenerator, unitOfWork, currentUser);

        // First order claims 6 of the 10 quoted units.
        var firstOrderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 15), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 6m)]),
            CancellationToken.None);
        firstOrderId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();

        // Second order claims the remaining 4 - should succeed exactly at the boundary.
        var secondOrderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 20), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 4m)]),
            CancellationToken.None);
        secondOrderId.Should().NotBeEmpty();

        _dbFactory.Context.ChangeTracker.Clear();

        // Third attempt against the now-zero remainder is rejected.
        var act = () => createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 25), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 1m)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING");
    }

    [Fact]
    public async Task Cancel_Should_ReleaseOutstandingQuantity_BackToSourceQuotation()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-4", quotedQuantity: 10m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var readStore = new PurchaseOrderSearchReadStore(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Bob Buyer");

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, supplierQuotationRepository, readStore, ActiveWarehouseMock().Object,
            new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var orderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 15), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelHandler = new CancelPurchaseOrderCommandHandler(purchaseOrderRepository, unitOfWork, currentUser);
        await cancelHandler.Handle(new CancelPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();

        // The full 10 units should be orderable again since the only claim was Cancelled.
        var secondOrderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 20), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m)]),
            CancellationToken.None);

        secondOrderId.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ManualCreate_Should_Succeed_WithNoSourceQuotation()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Bob Buyer");
        var productId = Guid.NewGuid();

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, Name: "Acme"));

        var productService = new Mock<IProductValidationService>();
        productService.Setup(s => s.GetAsync(productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductValidationResult(Exists: true, IsActive: true, IsPurchasable: true));

        var createHandler = new CreateManualPurchaseOrderCommandHandler(
            PurchaseOrderRepo(_dbFactory.Context), supplierService.Object, ActiveCurrencyMock().Object, productService.Object,
            ActiveWarehouseMock().Object, Mock.Of<ITaxProfileService>(), new PurchaseOrderNumberGenerator(_dbFactory.Context),
            unitOfWork, currentUser);

        var orderId = await createHandler.Handle(
            new CreateManualPurchaseOrderCommand(
                SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 2, 15), "FOB", "Net 30", null,
                [new CreateManualPurchaseOrderLineInput(productId, WarehouseId, 5m, 20m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var order = await PurchaseOrderRepo(_dbFactory.Context).GetByIdAsync(orderId);
        order!.SourceSupplierQuotationId.Should().BeNull();
        order.Lines.Should().ContainSingle(l => l.SourceSupplierQuotationLineId == null);
    }

    [Fact]
    public async Task Revise_Should_SupersedePreviousAndCarryForwardLines_WithoutDoubleCountingOutstandingQuantity()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-5", quotedQuantity: 10m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var readStore = new PurchaseOrderSearchReadStore(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Bob Buyer");

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, supplierQuotationRepository, readStore, ActiveWarehouseMock().Object,
            new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var orderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 15), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitHandler = new SubmitPurchaseOrderCommandHandler(
            purchaseOrderRepository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var reviseHandler = new RevisePurchaseOrderCommandHandler(purchaseOrderRepository, unitOfWork, currentUser);
        var revisionId = await reviseHandler.Handle(new RevisePurchaseOrderCommand(orderId, new DateOnly(2026, 3, 1)), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var previous = await purchaseOrderRepository.GetByIdAsync(orderId);
        previous!.Status.Should().Be(PurchaseOrderStatus.Cancelled);

        var revision = await purchaseOrderRepository.GetByIdAsync(revisionId);
        revision!.PreviousPurchaseOrderId.Should().Be(orderId);
        revision.Code.Should().Be($"{previous.Code}-R1");
        revision.Status.Should().Be(PurchaseOrderStatus.Draft);
        revision.Lines.Should().ContainSingle(l => l.SourceSupplierQuotationLineId == lineId && l.Quantity == 10m);

        // Net outstanding quantity is unaffected by the revision (previous Cancelled, revision claims the
        // same 10 units) - a fresh order for the full 10 must still be rejected.
        var act = () => createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 3, 5), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 1m)]),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("PURCHASE_ORDER_QUANTITY_EXCEEDS_OUTSTANDING");
    }

    /// <summary>Security-review regression test, same shape as SupplierQuotationPipelineEndToEndTests' own:
    /// a user authenticated against a different Company must not be able to read or act on this Company's
    /// Purchase Order merely by knowing its Guid.</summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_OrderBelongsToAnotherCompany()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-6");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, SupplierQuotationRepo(_dbFactory.Context), new PurchaseOrderSearchReadStore(_dbFactory.Context),
            ActiveWarehouseMock().Object, new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);

        var orderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 15), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetPurchaseOrderByIdQueryHandler(purchaseOrderRepository, otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetPurchaseOrderByIdQuery(orderId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_OrderBelongsToAnotherCompany()
    {
        var (quotationId, lineId, _) = await SeedAcceptedSupplierQuotationAsync("rfq-po-e2e-7");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var purchaseOrderRepository = PurchaseOrderRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreatePurchaseOrderFromSupplierQuotationCommandHandler(
            purchaseOrderRepository, SupplierQuotationRepo(_dbFactory.Context), new PurchaseOrderSearchReadStore(_dbFactory.Context),
            ActiveWarehouseMock().Object, new PurchaseOrderNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);

        var orderId = await createHandler.Handle(
            new CreatePurchaseOrderFromSupplierQuotationCommand(
                quotationId, new DateOnly(2026, 2, 15), null, null, null,
                [new CreatePurchaseOrderFromSupplierQuotationLineInput(lineId, WarehouseId, 10m)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var submitHandler = new SubmitPurchaseOrderCommandHandler(purchaseOrderRepository, Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitPurchaseOrderCommand(orderId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
