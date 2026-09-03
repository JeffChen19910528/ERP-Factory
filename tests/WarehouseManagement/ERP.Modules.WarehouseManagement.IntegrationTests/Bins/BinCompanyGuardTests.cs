using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Bins;

public class BinCompanyGuardTests
{
    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var bin = Bin.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "A-01-01-01", "A", "01", "01", "01", BinType.Storage,
            null, null, null, Guid.NewGuid());

        var act = () => bin.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var bin = Bin.Create(
            Guid.NewGuid(), companyId, Guid.NewGuid(), "A-01-01-01", "A", "01", "01", "01", BinType.Storage,
            null, null, null, Guid.NewGuid());

        var act = () => bin.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
