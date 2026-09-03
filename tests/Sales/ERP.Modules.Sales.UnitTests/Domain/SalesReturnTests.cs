using ERP.Modules.Sales.Domain.SalesReturns;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using SalesReturnAggregate = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class SalesReturnTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SalesOrderId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private static SalesReturnAggregate CreateSalesReturn() =>
        SalesReturnAggregate.Create(TenantId, CompanyId, "ret-001", SalesOrderId, CustomerId, WarehouseId, new DateOnly(2026, 1, 15), "Damaged goods", ActorId);

    [Fact]
    public void Create_Should_CreateDraftSalesReturn()
    {
        var salesReturn = CreateSalesReturn();

        salesReturn.Code.Should().Be("RET-001");
        salesReturn.Status.Should().Be(SalesReturnStatus.Draft);
        salesReturn.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SalesReturnCreated");
    }

    [Fact]
    public void AddLine_Should_ComputeLineTotal()
    {
        var salesReturn = CreateSalesReturn();

        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 3m, 50m, "Damaged", ActorId);

        salesReturn.Lines.Single().LineTotal.Should().Be(150m);
        salesReturn.TotalAmount.Should().Be(150m);
    }

    [Fact]
    public void Submit_Should_Throw_When_NoLines()
    {
        var salesReturn = CreateSalesReturn();

        var act = () => salesReturn.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_RETURN_NO_LINES");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughApproval()
    {
        var salesReturn = CreateSalesReturn();
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, null, ActorId);

        salesReturn.Submit(ActorId);
        salesReturn.Status.Should().Be(SalesReturnStatus.Submitted);

        salesReturn.Approve(ActorId);
        salesReturn.Status.Should().Be(SalesReturnStatus.Approved);
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var salesReturn = CreateSalesReturn();
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, null, ActorId);
        salesReturn.Submit(ActorId);

        var act = () => salesReturn.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SALES_RETURN_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyApproved()
    {
        var salesReturn = CreateSalesReturn();
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, null, ActorId);
        salesReturn.Submit(ActorId);
        salesReturn.Approve(ActorId);

        var act = () => salesReturn.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_RETURN_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Succeed_WhenSubmitted()
    {
        var salesReturn = CreateSalesReturn();
        salesReturn.AddLine(Guid.NewGuid(), Guid.NewGuid(), 1m, 100m, null, ActorId);
        salesReturn.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        salesReturn.AttachWorkflowInstance(workflowInstanceId, ActorId);

        salesReturn.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var salesReturn = CreateSalesReturn();

        var act = () => salesReturn.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SALES_RETURN_INVALID_TRANSITION");
    }
}
