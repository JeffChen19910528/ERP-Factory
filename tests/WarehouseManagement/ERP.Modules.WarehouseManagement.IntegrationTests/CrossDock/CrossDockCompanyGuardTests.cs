using ERP.Modules.WarehouseManagement.Application.CrossDock.Services;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.CrossDock;

public class CrossDockCompanyGuardTests
{
    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var task = CrossDockTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var task = CrossDockTaskAggregate.Create(
            Guid.NewGuid(), companyId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, null, null, null, null, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
