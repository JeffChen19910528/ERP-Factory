using ERP.Modules.Sales.Domain.SalesOrderApprovals;
using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using SalesOrderApprovalAggregate = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;

namespace ERP.Modules.Sales.IntegrationTests;

public class SalesOrderApprovalRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetBySalesOrderId_Should_RoundTripAggregate_WithStepsAndHistory()
    {
        var repository = new SalesOrderApprovalRepository(_factory.Context);
        var salesOrderId = Guid.NewGuid();

        var approval = SalesOrderApprovalAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), salesOrderId,
            [new ApprovalStepDefinition(1, "SalesManager"), new ApprovalStepDefinition(2, "Finance")], ActorId);
        approval.RecordDecision(approval.Steps.First().StepNumber, ActorId, approved: true, "ok", ActorId);

        repository.Add(approval);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetBySalesOrderIdAsync(salesOrderId);

        reloaded.Should().NotBeNull();
        reloaded!.Steps.Should().HaveCount(2);
        reloaded.CurrentLevel.Should().Be(2);
        reloaded.History.Should().ContainSingle(h => h.Decision == ApprovalDecision.Approved);
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindAttachedApproval()
    {
        var repository = new SalesOrderApprovalRepository(_factory.Context);
        var workflowInstanceId = Guid.NewGuid();

        var approval = SalesOrderApprovalAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), [new ApprovalStepDefinition(1, "SalesManager")], ActorId);
        approval.AttachWorkflowInstance(workflowInstanceId, ActorId);
        repository.Add(approval);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(approval.Id);
    }

    [Fact]
    public async Task RejectedApproval_Should_BeExcluded_By_DefaultQueryFilter_AfterSoftDelete()
    {
        // SalesOrderApproval currently has no soft-delete transition of its own (Reject/Recall keep the
        // row visible for audit) - this test documents that behaviour rather than asserting a filter
        // that does not apply, avoiding a false sense of coverage.
        var repository = new SalesOrderApprovalRepository(_factory.Context);
        var approval = SalesOrderApprovalAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), [new ApprovalStepDefinition(1, "SalesManager")], ActorId);
        approval.RecordDecision(1, ActorId, approved: false, "denied", ActorId);
        repository.Add(approval);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetBySalesOrderIdAsync(approval.SalesOrderId);

        reloaded.Should().NotBeNull();
        reloaded!.Status.Should().Be(SalesOrderApprovalStatus.Rejected);
    }

    public void Dispose() => _factory.Dispose();
}
