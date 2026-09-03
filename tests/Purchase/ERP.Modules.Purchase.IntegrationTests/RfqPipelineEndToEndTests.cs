using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.Rfqs.Commands.CloseRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.CreateRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.InviteRfqSupplier;
using ERP.Modules.Purchase.Application.Rfqs.Commands.ReviseRfq;
using ERP.Modules.Purchase.Application.Rfqs.Commands.SendRfq;
using ERP.Modules.Purchase.Application.Rfqs.EventHandlers;
using ERP.Modules.Purchase.Domain.PurchaseRequests;
using ERP.Modules.Purchase.Domain.Rfqs;
using ERP.Modules.Purchase.Domain.Rfqs.Events;
using ERP.Modules.Purchase.Infrastructure.ExternalServices;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IPurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using PurchaseRequestAggregate = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the RFQ pipeline: Create (from an Approved Purchase Request) -> Invite a
/// Supplier -> Send (notifies the invited Supplier) -> Close, plus the lazy-Expired transition and the
/// Revise/supersede flow. Only ISupplierValidationService is faked via Moq (the cross-module boundary) -
/// repository, unit of work, and every RFQ command handler are the real production implementation,
/// mirroring PurchaseRequestPipelineEndToEndTests' own approach.
/// </summary>
public class RfqPipelineEndToEndTests : IDisposable
{
    private readonly PurchaseDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();

    private static IRfqRepository RfqRepo(PurchaseDbContext context) => new RfqRepository(context);

    private static IPurchaseRequestRepository PurchaseRequestRepo(PurchaseDbContext context) => new PurchaseRequestRepository(context);

    private async Task<Guid> SeedApprovedPurchaseRequestAsync(string code, Guid productId, Guid warehouseId, decimal quantity)
    {
        var request = PurchaseRequestAggregate.Create(
            TenantId, CompanyId, code, Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(productId, "Widgets", quantity, warehouseId, null, ActorId);
        request.Submit(ActorId);
        request.Approve(ActorId);

        PurchaseRequestRepo(_dbFactory.Context).Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        return request.Id;
    }

    [Fact]
    public async Task FullPipeline_Should_CreateInviteSendNotifyAndClose()
    {
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-1", productId, warehouseId, 4m);

        var publishedNotifications = new List<INotification>();
        var publisherMock = new Mock<IPublisher>();
        publisherMock
            .Setup(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Callback<INotification, CancellationToken>((n, _) => publishedNotifications.Add(n))
            .Returns(Task.CompletedTask);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var purchaseRequestRepository = PurchaseRequestRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var numberGenerator = new RfqNumberGenerator(_dbFactory.Context);

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, Name: "Acme Supplies"));

        var createHandler = new CreateRfqCommandHandler(rfqRepository, purchaseRequestRepository, numberGenerator, unitOfWork, currentUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], new DateOnly(2026, 12, 31), "please quote"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var created = await rfqRepository.GetByIdAsync(rfqId);
        created!.Lines.Should().ContainSingle(l => l.ProductId == productId && l.Quantity == 4m);

        var inviteHandler = new InviteRfqSupplierCommandHandler(rfqRepository, supplierService.Object, unitOfWork, currentUser);
        await inviteHandler.Handle(new InviteRfqSupplierCommand(rfqId, SupplierId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var sendHandler = new SendRfqCommandHandler(rfqRepository, unitOfWork, currentUser);
        await sendHandler.Handle(new SendRfqCommand(rfqId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var sent = await rfqRepository.GetByIdAsync(rfqId);
        sent!.Status.Should().Be(RfqStatus.Sent);

        var sentDomainEvent = publishedNotifications
            .OfType<DomainEventNotification<RfqSent>>()
            .Should().ContainSingle().Subject;

        var notificationPublisher = new Mock<IPublisher>();
        NotificationRequested? captured = null;
        notificationPublisher
            .Setup(p => p.Publish(It.IsAny<NotificationRequested>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((n, _) => captured = (NotificationRequested)n)
            .Returns(Task.CompletedTask);

        var notificationHandler = new RfqSentNotificationHandler(notificationPublisher.Object, supplierService.Object);
        await notificationHandler.Handle(sentDomainEvent, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Recipient.Should().Be("Acme Supplies");

        _dbFactory.Context.ChangeTracker.Clear();
        var closeHandler = new CloseRfqCommandHandler(rfqRepository, unitOfWork, currentUser);
        await closeHandler.Handle(new CloseRfqCommand(rfqId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var closed = await rfqRepository.GetByIdAsync(rfqId);
        closed!.Status.Should().Be(RfqStatus.Closed);
    }

    /// <summary>
    /// Security-review regression test: a user authenticated against a different Company must not be able
    /// to read or act on this Company's RFQ merely by knowing its Guid (see RfqCompanyGuard's own doc
    /// comment for the finding this locks in).
    /// </summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_RfqBelongsToAnotherCompany()
    {
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-6", Guid.NewGuid(), Guid.NewGuid(), 1m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateRfqCommandHandler(
            rfqRepository, PurchaseRequestRepo(_dbFactory.Context), new RfqNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], new DateOnly(2026, 12, 31), null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new ERP.Modules.Purchase.Application.Rfqs.Queries.GetRfqById.GetRfqByIdQueryHandler(rfqRepository, otherCompanyUser);

        var act = () => getByIdHandler.Handle(new ERP.Modules.Purchase.Application.Rfqs.Queries.GetRfqById.GetRfqByIdQuery(rfqId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Send_Should_Throw_NotFound_When_RfqBelongsToAnotherCompany()
    {
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-7", Guid.NewGuid(), Guid.NewGuid(), 1m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateRfqCommandHandler(
            rfqRepository, PurchaseRequestRepo(_dbFactory.Context), new RfqNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], new DateOnly(2026, 12, 31), null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var sendHandler = new SendRfqCommandHandler(rfqRepository, unitOfWork, otherCompanyUser);

        var act = () => sendHandler.Handle(new SendRfqCommand(rfqId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Create_Should_Throw_When_SourcePurchaseRequestNotApproved()
    {
        var request = PurchaseRequestAggregate.Create(
            TenantId, CompanyId, "pr-rfq-e2e-2", Guid.NewGuid(), ActorId, "Alice", PurchaseRequestPriority.Medium,
            new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(Guid.NewGuid(), null, 1m, Guid.NewGuid(), null, ActorId);
        PurchaseRequestRepo(_dbFactory.Context).Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var createHandler = new CreateRfqCommandHandler(
            RfqRepo(_dbFactory.Context), PurchaseRequestRepo(_dbFactory.Context), new RfqNumberGenerator(_dbFactory.Context),
            unitOfWork, new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        var act = () => createHandler.Handle(new CreateRfqCommand([request.Id], new DateOnly(2026, 12, 31), null), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("RFQ_SOURCE_REQUEST_NOT_APPROVED");
    }

    [Fact]
    public async Task ExpirationLazyTransition_Should_ExpireSentRfq_When_NextCommandAttempted()
    {
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-3", Guid.NewGuid(), Guid.NewGuid(), 1m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var numberGenerator = new RfqNumberGenerator(_dbFactory.Context);

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, Name: "Acme Supplies"));

        var expirationDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);
        var createHandler = new CreateRfqCommandHandler(rfqRepository, PurchaseRequestRepo(_dbFactory.Context), numberGenerator, unitOfWork, currentUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], expirationDate, null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new InviteRfqSupplierCommandHandler(rfqRepository, supplierService.Object, unitOfWork, currentUser)
            .Handle(new InviteRfqSupplierCommand(rfqId, SupplierId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new SendRfqCommandHandler(rfqRepository, unitOfWork, currentUser).Handle(new SendRfqCommand(rfqId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var sent = await rfqRepository.GetByIdAsync(rfqId);
        sent!.ExpirationDate.Should().Be(expirationDate);

        sent.ApplyExpirationIfDue(expirationDate.AddDays(1), ActorId);
        sent.Status.Should().Be(RfqStatus.Expired);
    }

    [Fact]
    public async Task Revise_Should_SupersedePreviousAndCarryForwardLinesAndSuppliers()
    {
        var productId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-4", productId, warehouseId, 2m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var numberGenerator = new RfqNumberGenerator(_dbFactory.Context);

        var supplierService = new Mock<ISupplierValidationService>();
        supplierService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, Name: "Acme Supplies"));

        var createHandler = new CreateRfqCommandHandler(rfqRepository, PurchaseRequestRepo(_dbFactory.Context), numberGenerator, unitOfWork, currentUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], new DateOnly(2026, 12, 31), null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new InviteRfqSupplierCommandHandler(rfqRepository, supplierService.Object, unitOfWork, currentUser)
            .Handle(new InviteRfqSupplierCommand(rfqId, SupplierId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        await new SendRfqCommandHandler(rfqRepository, unitOfWork, currentUser).Handle(new SendRfqCommand(rfqId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var reviseHandler = new ReviseRfqCommandHandler(rfqRepository, unitOfWork, currentUser);
        var revisionId = await reviseHandler.Handle(new ReviseRfqCommand(rfqId, new DateOnly(2027, 1, 31)), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var previous = await rfqRepository.GetByIdAsync(rfqId);
        previous!.Status.Should().Be(RfqStatus.Cancelled);

        var revision = await rfqRepository.GetByIdAsync(revisionId);
        revision!.PreviousRfqId.Should().Be(rfqId);
        revision.Code.Should().Be($"{previous.Code}-R1");
        revision.Status.Should().Be(RfqStatus.Draft);
        revision.Lines.Should().ContainSingle(l => l.ProductId == productId && l.Quantity == 2m);
        revision.Suppliers.Should().ContainSingle(s => s.SupplierId == SupplierId);
    }

    [Fact]
    public async Task Revise_Should_Throw_When_PreviousIsDraft()
    {
        var purchaseRequestId = await SeedApprovedPurchaseRequestAsync("pr-rfq-e2e-5", Guid.NewGuid(), Guid.NewGuid(), 1m);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateRfqCommandHandler(
            rfqRepository, PurchaseRequestRepo(_dbFactory.Context), new RfqNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);
        var rfqId = await createHandler.Handle(new CreateRfqCommand([purchaseRequestId], new DateOnly(2026, 12, 31), null), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var reviseHandler = new ReviseRfqCommandHandler(rfqRepository, unitOfWork, currentUser);
        var act = () => reviseHandler.Handle(new ReviseRfqCommand(rfqId, new DateOnly(2027, 1, 31)), CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("RFQ_REVISION_INVALID_SOURCE");
    }

    public void Dispose() => _dbFactory.Dispose();
}
