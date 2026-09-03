using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Services;
using ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.WarehouseTasks;

public class WarehouseTaskCompanyGuardTests
{
    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var task = WarehouseTask.Create(
            Guid.NewGuid(), Guid.NewGuid(), WarehouseTaskType.PutAway, Guid.NewGuid(), Guid.NewGuid(), 1m, null, null,
            null, null, Guid.NewGuid(), WarehouseTaskPriority.Low, null, null, null, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var task = WarehouseTask.Create(
            Guid.NewGuid(), companyId, WarehouseTaskType.PutAway, Guid.NewGuid(), Guid.NewGuid(), 1m, null, null,
            null, null, Guid.NewGuid(), WarehouseTaskPriority.Low, null, null, null, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
