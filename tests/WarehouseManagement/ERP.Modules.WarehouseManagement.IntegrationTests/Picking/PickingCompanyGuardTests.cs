using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.Modules.WarehouseManagement.Domain.Picking;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Picking;

public class PickingCompanyGuardTests
{
    private static PickListAggregate CreatePickList(Guid companyId)
    {
        var line = new PickListLineInput(Guid.NewGuid(), Guid.NewGuid(), 10m, Guid.NewGuid(), true, Guid.NewGuid());
        return PickListAggregate.Create(Guid.NewGuid(), companyId, Guid.NewGuid(), Guid.NewGuid(), PickingStrategy.Directed, null, [line], Guid.NewGuid());
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var pickList = CreatePickList(Guid.NewGuid());

        var act = () => pickList.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var pickList = CreatePickList(companyId);

        var act = () => pickList.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
