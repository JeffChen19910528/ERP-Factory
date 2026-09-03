using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.SubmitSalesOrderForApproval;
using ERP.Modules.Sales.Domain.SalesOrderApprovals;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Moq;
using Xunit;
using ISalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;
using ISalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using SalesOrderStatus = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderStatus;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises the Workflow-integration orchestration this feature's "Workflow Integration" requirement
/// calls for: submitting an order must resolve a chain, create the SalesOrderApproval aggregate, start
/// a Workflow instance, and attach its id - all via mocked ports (Moq), since SalesOrder/
/// SalesOrderApproval themselves are plain aggregates that don't need mocking.
/// </summary>
public class SubmitSalesOrderForApprovalCommandHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private static SalesOrderAggregate CreateDraftOrder(decimal unitPrice = 1000m)
    {
        var order = SalesOrderAggregate.Create(
            TenantId, CompanyId, "SO-2026-000001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), null, null, null, null, null, ActorId);
        order.AddLine(Guid.NewGuid(), 1m, unitPrice, 0m, null, null, null, ActorId);
        order.ConfirmCreated();
        return order;
    }

    [Fact]
    public async Task Handle_Should_ResolveChain_CreateApproval_And_StartWorkflowInstance()
    {
        var order = CreateDraftOrder();
        var workflowInstanceId = Guid.NewGuid();

        var salesOrderRepository = new Mock<ISalesOrderRepository>();
        salesOrderRepository.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var approvalRepository = new Mock<ISalesOrderApprovalRepository>();
        approvalRepository.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync((SalesOrderApproval?)null);

        var customerValidationService = new Mock<ICustomerValidationService>();
        customerValidationService.Setup(s => s.GetAsync(order.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerValidationResult(true, true, "Standard"));

        var chainResolver = new Mock<IApprovalChainResolver>();
        chainResolver.Setup(r => r.Resolve(It.IsAny<ApprovalChainContext>()))
            .Returns([new ApprovalStepDefinition(1, "SalesManager")]);

        var workflowService = new Mock<IWorkflowService>();
        workflowService.Setup(s => s.StartApprovalAsync("SALES_APPROVAL", "Sales.SalesOrder", order.Id.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(workflowInstanceId);

        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);
        currentUser.SetupGet(c => c.TenantId).Returns(TenantId);

        var handler = new SubmitSalesOrderForApprovalCommandHandler(
            salesOrderRepository.Object, approvalRepository.Object, customerValidationService.Object,
            chainResolver.Object, workflowService.Object, unitOfWork.Object, currentUser.Object);

        var approvalId = await handler.Handle(new SubmitSalesOrderForApprovalCommand(order.Id), CancellationToken.None);

        approvalId.Should().NotBeEmpty();
        order.Status.Should().Be(SalesOrderStatus.PendingApproval);
        approvalRepository.Verify(r => r.Add(It.Is<SalesOrderApproval>(a => a.SalesOrderId == order.Id)), Times.Once);
        workflowService.Verify(s => s.StartApprovalAsync("SALES_APPROVAL", "Sales.SalesOrder", order.Id.ToString(), It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Resubmit_ExistingApproval_When_OnePreviouslyExists()
    {
        var order = CreateDraftOrder();
        var existingApproval = SalesOrderApproval.Create(TenantId, CompanyId, order.Id, [new ApprovalStepDefinition(1, "SalesManager")], ActorId);
        existingApproval.RecordDecision(1, ActorId, approved: false, "denied", ActorId);

        var salesOrderRepository = new Mock<ISalesOrderRepository>();
        salesOrderRepository.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var approvalRepository = new Mock<ISalesOrderApprovalRepository>();
        approvalRepository.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existingApproval);

        var customerValidationService = new Mock<ICustomerValidationService>();
        customerValidationService.Setup(s => s.GetAsync(order.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CustomerValidationResult(true, true, "Standard"));

        var chainResolver = new Mock<IApprovalChainResolver>();
        chainResolver.Setup(r => r.Resolve(It.IsAny<ApprovalChainContext>())).Returns([new ApprovalStepDefinition(1, "Finance")]);

        var workflowService = new Mock<IWorkflowService>();
        workflowService.Setup(s => s.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);
        currentUser.SetupGet(c => c.TenantId).Returns(TenantId);

        var handler = new SubmitSalesOrderForApprovalCommandHandler(
            salesOrderRepository.Object, approvalRepository.Object, customerValidationService.Object,
            chainResolver.Object, workflowService.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new SubmitSalesOrderForApprovalCommand(order.Id), CancellationToken.None);

        existingApproval.Status.Should().Be(SalesOrderApprovalStatus.Pending);
        existingApproval.Steps.Should().ContainSingle(s => s.ApproverRole == "Finance");
        approvalRepository.Verify(r => r.Add(It.IsAny<SalesOrderApproval>()), Times.Never);
        approvalRepository.Verify(r => r.Update(existingApproval), Times.Once);
    }
}
