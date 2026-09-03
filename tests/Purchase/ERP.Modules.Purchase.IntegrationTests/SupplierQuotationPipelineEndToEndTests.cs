using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CancelSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CreateSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.ReviseSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.Commands.SubmitSupplierQuotation;
using ERP.Modules.Purchase.Application.SupplierQuotations.EventHandlers;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.CompareSupplierQuotations;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.GetSupplierQuotationById;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.Modules.Purchase.Domain.Rfqs;
using ERP.Modules.Purchase.Domain.SupplierQuotations;
using ERP.Modules.Purchase.Infrastructure.ExternalServices;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the Supplier Quotation pipeline: Create (against a real Rfq + invited Supplier)
/// -> Submit -> Workflow announces a final Accepted outcome -> Notification raised; plus Revision,
/// Comparison, and cross-company isolation regression tests. Only ICurrencyValidationService/
/// ITaxProfileService/ISupplierValidationService are faked via Moq (the cross-module boundaries) -
/// repository, unit of work, and every Supplier Quotation command/event handler are the real production
/// implementation, mirroring RfqPipelineEndToEndTests' own approach.
/// </summary>
public class SupplierQuotationPipelineEndToEndTests : IDisposable
{
    private readonly PurchaseDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly Guid WorkflowInstanceId = Guid.NewGuid();

    private static IRfqRepository RfqRepo(PurchaseDbContext context) => new RfqRepository(context);

    private static ISupplierQuotationRepository SupplierQuotationRepo(PurchaseDbContext context) => new SupplierQuotationRepository(context);

    private async Task<(Guid RfqId, Guid ProductId)> SeedSentRfqWithInvitedSupplierAsync(string code, params Guid[] additionalSupplierIds)
    {
        var productId = Guid.NewGuid();
        var rfq = RfqAggregate.Create(
            TenantId, CompanyId, code, new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null,
            [Guid.NewGuid()], [new RfqLineInput(productId, "Widgets", 10m, Guid.NewGuid())], ActorId);
        rfq.InviteSupplier(SupplierId, DateTimeOffset.UtcNow, ActorId);
        foreach (var supplierId in additionalSupplierIds)
        {
            rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);
        }

        rfq.Send(ActorId);

        RfqRepo(_dbFactory.Context).Add(rfq);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        return (rfq.Id, productId);
    }

    private static Mock<ICurrencyValidationService> ActiveCurrencyMock()
    {
        var mock = new Mock<ICurrencyValidationService>();
        mock.Setup(s => s.GetAsync(CurrencyId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CurrencyValidationResult(Exists: true, IsActive: true));
        return mock;
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitAcceptAndNotifySupplier()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-1");

        var publishedNotifications = new List<INotification>();
        var publisherMock = new Mock<IPublisher>();
        publisherMock
            .Setup(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Callback<INotification, CancellationToken>((n, _) => publishedNotifications.Add(n))
            .Returns(Task.CompletedTask);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var rfqRepository = RfqRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var numberGenerator = new SupplierQuotationNumberGenerator(_dbFactory.Context);
        var currencyService = ActiveCurrencyMock();
        var taxProfileService = new Mock<ITaxProfileService>();

        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, rfqRepository, currencyService.Object, taxProfileService.Object, numberGenerator, unitOfWork, currentUser);

        var lines = new[] { new CreateSupplierQuotationLineInput(productId, 10m, 5.5m, 0m, null) };
        var quotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, "FOB", "Net 30", null, lines),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var workflowService = new Mock<IWorkflowService>();
        workflowService.Setup(s => s.StartApprovalAsync("SupplierQuotationApproval", "Purchase.SupplierQuotation", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorkflowInstanceId);

        var submitHandler = new SubmitSupplierQuotationCommandHandler(supplierQuotationRepository, workflowService.Object, unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitSupplierQuotationCommand(quotationId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await supplierQuotationRepository.GetByIdAsync(quotationId);
        submitted!.Status.Should().Be(SupplierQuotationStatus.Submitted);
        submitted.WorkflowInstanceId.Should().Be(WorkflowInstanceId);

        publishedNotifications.Clear();
        var outcomeHandler = new SupplierQuotationWorkflowOutcomeHandler(supplierQuotationRepository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.SupplierQuotation", quotationId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var accepted = await supplierQuotationRepository.GetByIdAsync(quotationId);
        accepted!.Status.Should().Be(SupplierQuotationStatus.Accepted);

        var acceptedDomainEvent = publishedNotifications
            .OfType<DomainEventNotification<ERP.Modules.Purchase.Domain.SupplierQuotations.Events.SupplierQuotationAccepted>>()
            .Should().ContainSingle().Subject;

        var supplierValidationService = new Mock<ISupplierValidationService>();
        supplierValidationService.Setup(s => s.GetAsync(SupplierId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, Name: "Acme Supplies"));

        var notificationPublisher = new Mock<IPublisher>();
        NotificationRequested? captured = null;
        notificationPublisher
            .Setup(p => p.Publish(It.IsAny<NotificationRequested>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((n, _) => captured = (NotificationRequested)n)
            .Returns(Task.CompletedTask);

        var notificationHandler = new SupplierQuotationAcceptedNotificationHandler(notificationPublisher.Object, supplierValidationService.Object);
        await notificationHandler.Handle(acceptedDomainEvent, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Recipient.Should().Be("Acme Supplies");
    }

    [Fact]
    public async Task Create_Should_Throw_When_ProductNotOnRfq()
    {
        var (rfqId, _) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-2");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = new CreateSupplierQuotationCommandHandler(
            SupplierQuotationRepo(_dbFactory.Context), RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var unrelatedProductId = Guid.NewGuid();
        var lines = new[] { new CreateSupplierQuotationLineInput(unrelatedProductId, 1m, 1m, 0m, null) };
        var act = () => createHandler.Handle(
            new CreateSupplierQuotationCommand(rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, null, null, null, lines),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("SUPPLIER_QUOTATION_PRODUCT_NOT_ON_RFQ");
    }

    [Fact]
    public async Task Create_Should_Throw_When_SupplierNotInvited()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-3");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = new CreateSupplierQuotationCommandHandler(
            SupplierQuotationRepo(_dbFactory.Context), RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var uninvitedSupplierId = Guid.NewGuid();
        var lines = new[] { new CreateSupplierQuotationLineInput(productId, 1m, 1m, 0m, null) };
        var act = () => createHandler.Handle(
            new CreateSupplierQuotationCommand(rfqId, uninvitedSupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, null, null, null, lines),
            CancellationToken.None);

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Which.ErrorCode.Should().Be("SUPPLIER_QUOTATION_SUPPLIER_NOT_INVITED");
    }

    [Fact]
    public async Task Revise_Should_SupersedePreviousAndCarryForwardLines()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-4");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var lines = new[] { new CreateSupplierQuotationLineInput(productId, 10m, 5.5m, 0m, null) };
        var quotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 7, "FOB", "Net 30", null, lines),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitHandler = new SubmitSupplierQuotationCommandHandler(
            supplierQuotationRepository, Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitSupplierQuotationCommand(quotationId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var reviseHandler = new ReviseSupplierQuotationCommandHandler(supplierQuotationRepository, unitOfWork, currentUser);
        var revisionId = await reviseHandler.Handle(new ReviseSupplierQuotationCommand(quotationId, new DateOnly(2027, 1, 31)), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var previous = await supplierQuotationRepository.GetByIdAsync(quotationId);
        previous!.Status.Should().Be(SupplierQuotationStatus.Cancelled);

        var revision = await supplierQuotationRepository.GetByIdAsync(revisionId);
        revision!.PreviousSupplierQuotationId.Should().Be(quotationId);
        revision.Code.Should().Be($"{previous.Code}-R1");
        revision.Status.Should().Be(SupplierQuotationStatus.Draft);
        revision.Lines.Should().ContainSingle(l => l.ProductId == productId && l.Quantity == 10m);
    }

    [Fact]
    public async Task Compare_Should_ReturnCorrectPricingAndRecommendedSupplier()
    {
        var secondSupplierId = Guid.NewGuid();
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-5", secondSupplierId);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var taxProfileService = Mock.Of<ITaxProfileService>();

        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            taxProfileService, new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        // Cheaper, faster - should score higher and be recommended.
        var cheapQuotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 5, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 5m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        // More expensive, slower.
        var expensiveQuotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfqId, secondSupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 20, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 10m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var compareHandler = new CompareSupplierQuotationsQueryHandler(
            RfqRepo(_dbFactory.Context), supplierQuotationRepository, taxProfileService,
            new DefaultSupplierQuotationScoringPolicy(), currentUser);

        var result = await compareHandler.Handle(new CompareSupplierQuotationsQuery(rfqId, null, null), CancellationToken.None);

        result.Items.Should().HaveCount(2);
        result.RecommendedSupplierQuotationId.Should().Be(cheapQuotationId);
        result.RecommendedSupplierId.Should().Be(SupplierId);

        var cheapItem = result.Items.Single(i => i.SupplierQuotationId == cheapQuotationId);
        var expensiveItem = result.Items.Single(i => i.SupplierQuotationId == expensiveQuotationId);
        cheapItem.TotalPrice.Should().Be(50m);
        expensiveItem.TotalPrice.Should().Be(100m);
        cheapItem.Score.Should().BeGreaterThan(expensiveItem.Score);
        cheapItem.IsRecommended.Should().BeTrue();
        expensiveItem.IsRecommended.Should().BeFalse();
    }

    [Fact]
    public async Task Compare_Should_ReturnEmptyResult_When_AllQuotationsCancelled()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-6");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, currentUser);

        var quotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 5, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 5m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var cancelHandler = new CancelSupplierQuotationCommandHandler(supplierQuotationRepository, unitOfWork, currentUser);
        await cancelHandler.Handle(new CancelSupplierQuotationCommand(quotationId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var compareHandler = new CompareSupplierQuotationsQueryHandler(
            RfqRepo(_dbFactory.Context), supplierQuotationRepository, Mock.Of<ITaxProfileService>(),
            new DefaultSupplierQuotationScoringPolicy(), currentUser);

        var result = await compareHandler.Handle(new CompareSupplierQuotationsQuery(rfqId, null, null), CancellationToken.None);

        result.Items.Should().BeEmpty();
        result.RecommendedSupplierQuotationId.Should().BeNull();
    }

    /// <summary>Security-review regression test, same shape as RfqPipelineEndToEndTests' own: a user
    /// authenticated against a different Company must not be able to read or act on this Company's
    /// Supplier Quotation merely by knowing its Guid.</summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_QuotationBelongsToAnotherCompany()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-7");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);

        var quotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 5, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 5m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetSupplierQuotationByIdQueryHandler(supplierQuotationRepository, otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetSupplierQuotationByIdQuery(quotationId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_QuotationBelongsToAnotherCompany()
    {
        var (rfqId, productId) = await SeedSentRfqWithInvitedSupplierAsync("rfq-sq-e2e-8");

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var supplierQuotationRepository = SupplierQuotationRepo(_dbFactory.Context);
        var owningCompanyUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var createHandler = new CreateSupplierQuotationCommandHandler(
            supplierQuotationRepository, RfqRepo(_dbFactory.Context), ActiveCurrencyMock().Object,
            Mock.Of<ITaxProfileService>(), new SupplierQuotationNumberGenerator(_dbFactory.Context), unitOfWork, owningCompanyUser);

        var quotationId = await createHandler.Handle(
            new CreateSupplierQuotationCommand(
                rfqId, SupplierId, CurrencyId, 1.0m, new DateOnly(2026, 12, 31), 5, null, null, null,
                [new CreateSupplierQuotationLineInput(productId, 10m, 5m, 0m, null)]),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var submitHandler = new SubmitSupplierQuotationCommandHandler(supplierQuotationRepository, Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitSupplierQuotationCommand(quotationId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
