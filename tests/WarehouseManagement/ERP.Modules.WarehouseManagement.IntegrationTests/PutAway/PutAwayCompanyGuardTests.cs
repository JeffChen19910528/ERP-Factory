using ERP.Modules.WarehouseManagement.Application.PutAway.Services;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.PutAway;

public class PutAwayCompanyGuardTests
{
    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var task = PutAwayTaskAggregate.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), PutAwayStrategy.FixedBin, Guid.NewGuid(), true, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var task = PutAwayTaskAggregate.Create(
            Guid.NewGuid(), companyId, Guid.NewGuid(), PutAwayStrategy.FixedBin, Guid.NewGuid(), true, Guid.NewGuid());

        var act = () => task.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
