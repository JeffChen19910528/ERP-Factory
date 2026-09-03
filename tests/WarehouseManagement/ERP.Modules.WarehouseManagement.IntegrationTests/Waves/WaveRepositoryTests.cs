using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Waves;

public class WaveRepositoryTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _factory = new();
    private readonly WaveRepository _repository;
    private static readonly Guid CompanyId = Guid.NewGuid();

    public WaveRepositoryTests()
    {
        _repository = new WaveRepository(_factory.Context);
    }

    private static WaveAggregate CreateWave(out Guid pickListId, Guid? companyId = null, WaveStatus status = WaveStatus.Draft)
    {
        pickListId = Guid.NewGuid();
        var member = new WaveLineInput(pickListId, Guid.NewGuid());
        var wave = WaveAggregate.Create(
            Guid.NewGuid(), companyId ?? CompanyId, Guid.NewGuid(), WavePriority.High, "Remark", [member], Guid.NewGuid());

        if (status == WaveStatus.Released)
        {
            wave.Release(Guid.NewGuid());
        }
        else if (status == WaveStatus.Cancelled)
        {
            wave.Cancel(Guid.NewGuid());
        }

        return wave;
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_IncludingLines()
    {
        var wave = CreateWave(out var pickListId);

        _repository.Add(wave);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(wave.Id);

        loaded.Should().NotBeNull();
        loaded!.Lines.Should().ContainSingle();
        loaded.Lines.First().PickListId.Should().Be(pickListId);
        loaded.Status.Should().Be(WaveStatus.Draft);
    }

    [Fact]
    public async Task GetActiveMemberPickListIdsAsync_Should_ReturnOnly_DraftAndReleasedMembers()
    {
        var draftWave = CreateWave(out var draftPickListId, CompanyId, WaveStatus.Draft);
        var releasedWave = CreateWave(out var releasedPickListId, CompanyId, WaveStatus.Released);
        var cancelledWave = CreateWave(out var cancelledPickListId, CompanyId, WaveStatus.Cancelled);

        _repository.Add(draftWave);
        _repository.Add(releasedWave);
        _repository.Add(cancelledWave);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var activeIds = await _repository.GetActiveMemberPickListIdsAsync(CompanyId);

        activeIds.Should().Contain(draftPickListId);
        activeIds.Should().Contain(releasedPickListId);
        activeIds.Should().NotContain(cancelledPickListId);
    }

    [Fact]
    public async Task GetByMemberPickListIdAsync_Should_FindOwningWave()
    {
        var wave = CreateWave(out var pickListId);

        _repository.Add(wave);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByMemberPickListIdAsync(pickListId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(wave.Id);
    }

    [Fact]
    public async Task Update_Should_PersistStatusMutations()
    {
        var wave = CreateWave(out _);
        _repository.Add(wave);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(wave.Id);
        loaded!.Release(Guid.NewGuid());

        _repository.Update(loaded);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await _repository.GetByIdAsync(wave.Id);
        reloaded!.Status.Should().Be(WaveStatus.Released);
    }

    public void Dispose() => _factory.Dispose();
}
