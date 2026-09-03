using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveLineInput = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveLineInput;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;

namespace ERP.Modules.WarehouseManagement.UnitTests.Waves;

public class WaveTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static WaveLineInput Member() => new(Guid.NewGuid(), Guid.NewGuid());

    private static WaveAggregate CreateWave(params WaveLineInput[] members) =>
        WaveAggregate.Create(TenantId, CompanyId, WarehouseId, WavePriority.Medium, null, members, ActorId);

    [Fact]
    public void Create_Should_SetDraftStatus_And_DeriveLines()
    {
        var wave = CreateWave(Member(), Member());

        wave.Status.Should().Be(WaveStatus.Draft);
        wave.Lines.Should().HaveCount(2);
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseIdEmpty()
    {
        var act = () => WaveAggregate.Create(TenantId, CompanyId, Guid.Empty, WavePriority.Medium, null, [Member()], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "WAVE_WAREHOUSE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_NoMembers()
    {
        var act = () => WaveAggregate.Create(TenantId, CompanyId, WarehouseId, WavePriority.Medium, null, [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_NO_MEMBERS");
    }

    [Fact]
    public void ChangePriority_Should_Succeed_WhileNotTerminal()
    {
        var wave = CreateWave(Member());

        wave.ChangePriority(WavePriority.Urgent, ActorId);

        wave.Priority.Should().Be(WavePriority.Urgent);
    }

    [Fact]
    public void ChangePriority_Should_Throw_When_Cancelled()
    {
        var wave = CreateWave(Member());
        wave.Cancel(ActorId);

        var act = () => wave.ChangePriority(WavePriority.High, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_INVALID_TRANSITION");
    }

    [Fact]
    public void Release_Should_Succeed_When_Draft()
    {
        var wave = CreateWave(Member());

        wave.Release(ActorId);

        wave.Status.Should().Be(WaveStatus.Released);
    }

    [Fact]
    public void Release_Should_Throw_When_NotDraft()
    {
        var wave = CreateWave(Member());
        wave.Release(ActorId);

        var act = () => wave.Release(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_INVALID_TRANSITION");
    }

    [Fact]
    public void Complete_Should_Succeed_When_Released()
    {
        var wave = CreateWave(Member());
        wave.Release(ActorId);

        wave.Complete(ActorId);

        wave.Status.Should().Be(WaveStatus.Completed);
    }

    [Fact]
    public void Complete_Should_Throw_When_NotReleased()
    {
        var wave = CreateWave(Member());

        var act = () => wave.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_INVALID_TRANSITION");
    }

    [Fact]
    public void Cancel_Should_Succeed_From_Draft()
    {
        var wave = CreateWave(Member());

        wave.Cancel(ActorId);

        wave.Status.Should().Be(WaveStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Succeed_From_Released()
    {
        var wave = CreateWave(Member());
        wave.Release(ActorId);

        wave.Cancel(ActorId);

        wave.Status.Should().Be(WaveStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_AlreadyTerminal()
    {
        var wave = CreateWave(Member());
        wave.Cancel(ActorId);

        var act = () => wave.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAVE_INVALID_TRANSITION");
    }
}
