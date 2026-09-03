using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Waves;

public class WaveCompanyGuardTests
{
    private static WaveAggregate CreateWave(Guid companyId)
    {
        var member = new WaveLineInput(Guid.NewGuid(), Guid.NewGuid());
        return WaveAggregate.Create(Guid.NewGuid(), companyId, Guid.NewGuid(), WavePriority.Medium, null, [member], Guid.NewGuid());
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var wave = CreateWave(Guid.NewGuid());

        var act = () => wave.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var wave = CreateWave(companyId);

        var act = () => wave.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
