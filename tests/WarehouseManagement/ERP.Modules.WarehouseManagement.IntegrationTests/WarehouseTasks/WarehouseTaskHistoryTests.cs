using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.EventHandlers;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.Events;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.WarehouseTasks;

/// <summary>Directly exercises WarehouseTaskHistoryEventHandler -> WarehouseTaskHistoryStore (the "Task
/// History" mechanism, Business Rule 5) without depending on the full MediatR publish pipeline the command
/// handlers themselves use (those tests use Mock.Of&lt;IPublisher&gt;(), a no-op, per this platform's existing
/// pipeline-test convention - see StockTransferPipelineEndToEndTests).</summary>
public class WarehouseTaskHistoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();

    [Fact]
    public async Task History_Should_RecordEveryTransition_InOrder()
    {
        var store = new WarehouseTaskHistoryStore(_factory.Context);
        var handler = new WarehouseTaskHistoryEventHandler(store);
        var taskId = Guid.NewGuid();

        await handler.Handle(new DomainEventNotification<WarehouseTaskCreated>(
            new WarehouseTaskCreated(taskId, Guid.NewGuid(), Guid.NewGuid(), WarehouseTaskType.Movement, Guid.NewGuid(), Guid.NewGuid(), 5m)),
            CancellationToken.None);

        await handler.Handle(new DomainEventNotification<WarehouseTaskAssigned>(
            new WarehouseTaskAssigned(taskId, Guid.NewGuid(), "Alice")), CancellationToken.None);

        await handler.Handle(new DomainEventNotification<WarehouseTaskPriorityChanged>(
            new WarehouseTaskPriorityChanged(taskId, WarehouseTaskPriority.Low, WarehouseTaskPriority.Urgent)), CancellationToken.None);

        await handler.Handle(new DomainEventNotification<WarehouseTaskStarted>(new WarehouseTaskStarted(taskId)), CancellationToken.None);
        await handler.Handle(new DomainEventNotification<WarehouseTaskCompleted>(new WarehouseTaskCompleted(taskId)), CancellationToken.None);

        var history = await store.GetHistoryAsync(taskId);

        history.Should().HaveCount(5);
        history.Select(h => h.EventType).Should().ContainInOrder("Created", "Assigned", "PriorityChanged", "Started", "Completed");
    }

    [Fact]
    public async Task History_Should_BeScoped_ToItsOwnWarehouseTask()
    {
        var store = new WarehouseTaskHistoryStore(_factory.Context);
        var handler = new WarehouseTaskHistoryEventHandler(store);
        var taskId = Guid.NewGuid();
        var otherTaskId = Guid.NewGuid();

        await handler.Handle(new DomainEventNotification<WarehouseTaskCreated>(
            new WarehouseTaskCreated(taskId, Guid.NewGuid(), Guid.NewGuid(), WarehouseTaskType.PutAway, Guid.NewGuid(), Guid.NewGuid(), 1m)),
            CancellationToken.None);
        await handler.Handle(new DomainEventNotification<WarehouseTaskCreated>(
            new WarehouseTaskCreated(otherTaskId, Guid.NewGuid(), Guid.NewGuid(), WarehouseTaskType.PutAway, Guid.NewGuid(), Guid.NewGuid(), 1m)),
            CancellationToken.None);

        var history = await store.GetHistoryAsync(taskId);

        history.Should().HaveCount(1);
    }

    public void Dispose() => _factory.Dispose();
}
