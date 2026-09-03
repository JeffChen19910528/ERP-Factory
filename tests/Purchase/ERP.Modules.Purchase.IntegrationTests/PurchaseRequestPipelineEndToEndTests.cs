using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CancelPurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CreatePurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Commands.SubmitPurchaseRequest;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.Modules.Purchase.Application.PurchaseRequests.EventHandlers;
using ERP.Modules.Purchase.Application.PurchaseRequests.Queries.GetPurchaseRequestById;
using ERP.Modules.Purchase.Domain.PurchaseRequests;
using ERP.Modules.Purchase.Domain.PurchaseRequests.Events;
using ERP.Modules.Purchase.Infrastructure.Persistence;
using ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using PurchaseRequestRepositoryInterface = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>
/// True end-to-end proof of the full Purchase Request pipeline: Create -> Submit (starts a Workflow
/// approval instance) -> the Workflow module announces a final Approved outcome -> the aggregate
/// transitions and the requester is notified. Only the cross-module boundaries (Department/Product/
/// Warehouse validation, Workflow) are faked via Moq - repository, unit of work, and every Purchase
/// command/event handler are the real production implementation, mirroring
/// RolePermissionAssignmentEndToEndTests' own approach in ImportExport.
/// </summary>
public class PurchaseRequestPipelineEndToEndTests : IDisposable
{
    private readonly PurchaseDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid DepartmentId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid WorkflowInstanceId = Guid.NewGuid();

    private static PurchaseRequestRepositoryInterface Repository(PurchaseDbContext context) => new PurchaseRequestRepository(context);

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitApproveAndNotifyRequester()
    {
        var publishedNotifications = new List<INotification>();
        var publisherMock = new Mock<IPublisher>();
        publisherMock
            .Setup(p => p.Publish(It.IsAny<INotification>(), It.IsAny<CancellationToken>()))
            .Callback<INotification, CancellationToken>((n, _) => publishedNotifications.Add(n))
            .Returns(Task.CompletedTask);

        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var repository = Repository(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var departmentService = new Mock<IDepartmentValidationService>();
        departmentService.Setup(s => s.GetAsync(DepartmentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DepartmentValidationResult(Exists: true, IsActive: true));

        var productService = new Mock<IProductValidationService>();
        productService.Setup(s => s.GetAsync(ProductId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductValidationResult(Exists: true, IsActive: true, IsPurchasable: true));

        var warehouseService = new Mock<IWarehouseValidationService>();
        warehouseService.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new WarehouseValidationResult(Exists: true, IsActive: true));

        var workflowService = new Mock<IWorkflowService>();
        workflowService.Setup(s => s.StartApprovalAsync("PurchaseRequestApproval", "Purchase.PurchaseRequest", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(WorkflowInstanceId);

        var createHandler = new CreatePurchaseRequestCommandHandler(
            repository, departmentService.Object, productService.Object, warehouseService.Object, unitOfWork, currentUser);

        var lines = new[] { new PurchaseRequestLineInput(ProductId, "Laptops", 3m, WarehouseId, null) };
        var requestId = await createHandler.Handle(
            new CreatePurchaseRequestCommand("pr-e2e-1", DepartmentId, PurchaseRequestPriority.High, new DateOnly(2026, 12, 31), "CC-1", "BUD-1", null, lines),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitHandler = new SubmitPurchaseRequestCommandHandler(repository, workflowService.Object, unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseRequestCommand(requestId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await repository.GetByIdAsync(requestId);
        submitted!.Status.Should().Be(PurchaseRequestStatus.Submitted);
        submitted.WorkflowInstanceId.Should().Be(WorkflowInstanceId);

        publishedNotifications.Clear();
        var outcomeHandler = new PurchaseRequestWorkflowOutcomeHandler(repository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.PurchaseRequest", requestId.ToString(), IsApproved: true, IsFinal: true, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var approved = await repository.GetByIdAsync(requestId);
        approved!.Status.Should().Be(PurchaseRequestStatus.Approved);

        var approvedDomainEvent = publishedNotifications
            .OfType<DomainEventNotification<PurchaseRequestApproved>>()
            .Should().ContainSingle().Subject;

        var notificationPublisher = new Mock<IPublisher>();
        NotificationRequested? captured = null;
        notificationPublisher
            .Setup(p => p.Publish(It.IsAny<NotificationRequested>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((n, _) => captured = (NotificationRequested)n)
            .Returns(Task.CompletedTask);

        var notificationHandler = new PurchaseRequestApprovedNotificationHandler(notificationPublisher.Object);
        await notificationHandler.Handle(approvedDomainEvent, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Recipient.Should().Be("Alice");
        captured.Subject.Should().Be("Purchase Request approved");
    }

    [Fact]
    public async Task WorkflowOutcomeHandler_Should_Ignore_NonFinalApproval()
    {
        var publisherMock = new Mock<IPublisher>();
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, publisherMock.Object);
        var repository = Repository(_dbFactory.Context);

        var request = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest.Create(
            TenantId, CompanyId, "pr-e2e-2", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(ProductId, null, 1m, WarehouseId, null, ActorId);
        request.Submit(ActorId);
        request.AttachWorkflowInstance(WorkflowInstanceId, ActorId);
        repository.Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var outcomeHandler = new PurchaseRequestWorkflowOutcomeHandler(repository, unitOfWork);
        await outcomeHandler.Handle(
            new ApprovalOutcomeAnnounced(WorkflowInstanceId, "Purchase.PurchaseRequest", request.Id.ToString(), IsApproved: true, IsFinal: false, Reason: null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(request.Id);
        reloaded!.Status.Should().Be(PurchaseRequestStatus.Submitted, "a non-final intermediate approval level must not transition the document");
    }

    /// <summary>Security-hotfix regression test (Phase 4.1 Purchase Security Hotfix, closing the Purchase
    /// Module Acceptance Review's Critical finding): a user authenticated against a different Company must
    /// not be able to read this Company's Purchase Request merely by knowing its Guid. Mirrors
    /// RfqPipelineEndToEndTests'/GoodsReceiptPipelineEndToEndTests' own equivalent tests exactly.</summary>
    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_RequestBelongsToAnotherCompany()
    {
        var repository = Repository(_dbFactory.Context);
        var request = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest.Create(
            TenantId, CompanyId, "pr-sec-1", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(ProductId, null, 1m, WarehouseId, null, ActorId);
        repository.Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetPurchaseRequestByIdQueryHandler(repository, otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetPurchaseRequestByIdQuery(request.Id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Submit_Should_Throw_NotFound_When_RequestBelongsToAnotherCompany()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var repository = Repository(_dbFactory.Context);
        var request = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest.Create(
            TenantId, CompanyId, "pr-sec-2", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(ProductId, null, 1m, WarehouseId, null, ActorId);
        repository.Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var submitHandler = new SubmitPurchaseRequestCommandHandler(repository, Mock.Of<IWorkflowService>(), unitOfWork, otherCompanyUser);

        var act = () => submitHandler.Handle(new SubmitPurchaseRequestCommand(request.Id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Cancel_Should_Throw_NotFound_When_RequestBelongsToAnotherCompany()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var repository = Repository(_dbFactory.Context);
        var request = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest.Create(
            TenantId, CompanyId, "pr-sec-3", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(ProductId, null, 1m, WarehouseId, null, ActorId);
        repository.Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var cancelHandler = new CancelPurchaseRequestCommandHandler(repository, unitOfWork, otherCompanyUser);

        var act = () => cancelHandler.Handle(new CancelPurchaseRequestCommand(request.Id), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    /// <summary>Confirms the fix does not change business behavior for the legitimate, same-Company case -
    /// GetById and Submit both still succeed exactly as before when the caller does belong to the Purchase
    /// Request's own Company.</summary>
    [Fact]
    public async Task GetById_And_Submit_Should_StillSucceed_When_SameCompany()
    {
        var unitOfWork = new PurchaseUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var repository = Repository(_dbFactory.Context);
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var request = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest.Create(
            TenantId, CompanyId, "pr-sec-4", DepartmentId, ActorId, "Alice", PurchaseRequestPriority.Low,
            new DateOnly(2026, 12, 31), new DateOnly(2026, 1, 1), null, null, null, ActorId);
        request.AddLine(ProductId, null, 1m, WarehouseId, null, ActorId);
        repository.Add(request);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var getByIdHandler = new GetPurchaseRequestByIdQueryHandler(repository, currentUser);
        var dto = await getByIdHandler.Handle(new GetPurchaseRequestByIdQuery(request.Id), CancellationToken.None);
        dto.Id.Should().Be(request.Id);

        var submitHandler = new SubmitPurchaseRequestCommandHandler(
            repository,
            Mock.Of<IWorkflowService>(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()) == Task.FromResult(Guid.NewGuid())),
            unitOfWork, currentUser);
        await submitHandler.Handle(new SubmitPurchaseRequestCommand(request.Id), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var submitted = await repository.GetByIdAsync(request.Id);
        submitted!.Status.Should().Be(PurchaseRequestStatus.Submitted);
    }

    public void Dispose() => _dbFactory.Dispose();
}
