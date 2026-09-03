using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;

namespace ERP.Modules.WarehouseManagement.UnitTests.PutAway;

public class PutAwayTaskTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseTaskId = Guid.NewGuid();
    private static readonly Guid SuggestedBinId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PutAwayTaskAggregate CreateDirected() =>
        PutAwayTaskAggregate.Create(TenantId, CompanyId, WarehouseTaskId, PutAwayStrategy.NearestEmptyBin, SuggestedBinId, true, ActorId);

    private static PutAwayTaskAggregate CreateManual() =>
        PutAwayTaskAggregate.Create(TenantId, CompanyId, WarehouseTaskId, PutAwayStrategy.Manual, SuggestedBinId, false, ActorId);

    [Fact]
    public void Create_Should_SetSuggestedStatus()
    {
        var task = CreateDirected();

        task.Status.Should().Be(PutAwayTaskStatus.Suggested);
        task.SuggestedBinId.Should().Be(SuggestedBinId);
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseTaskIdEmpty()
    {
        var act = () => PutAwayTaskAggregate.Create(TenantId, CompanyId, Guid.Empty, PutAwayStrategy.FixedBin, SuggestedBinId, true, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PUT_AWAY_WAREHOUSE_TASK_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_SuggestedBinIdEmpty()
    {
        var act = () => PutAwayTaskAggregate.Create(TenantId, CompanyId, WarehouseTaskId, PutAwayStrategy.FixedBin, Guid.Empty, true, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PUT_AWAY_SUGGESTED_BIN_REQUIRED");
    }

    [Fact]
    public void RecordBinConfirmation_Directed_Should_FlagException_When_Mismatch()
    {
        var task = CreateDirected();

        task.RecordBinConfirmation(Guid.NewGuid(), isMatch: false, ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Exception);
        task.ExceptionReason.Should().Be("PUT_AWAY_BIN_MISMATCH");
    }

    [Fact]
    public void RecordBinConfirmation_Manual_Should_AcceptSubstitution_AsMatch()
    {
        var task = CreateManual();
        var differentBinId = Guid.NewGuid();

        // Manual: the Application layer computes isMatch=true for any Bin (Business Rule 4) - the
        // aggregate itself only records the pre-computed outcome.
        task.RecordBinConfirmation(differentBinId, isMatch: true, ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Suggested);
        task.ConfirmedBinId.Should().Be(differentBinId);
    }

    [Fact]
    public void RecordItemConfirmation_Should_FlagException_When_Mismatch()
    {
        var task = CreateDirected();

        task.RecordItemConfirmation("LOT-2", null, null, isMatch: false, ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Exception);
        task.ExceptionReason.Should().Be("PUT_AWAY_ITEM_MISMATCH");
    }

    [Fact]
    public void BothConfirmations_Should_TransitionToConfirmed()
    {
        var task = CreateDirected();

        task.RecordBinConfirmation(SuggestedBinId, isMatch: true, ActorId);
        task.RecordItemConfirmation("LOT-1", null, null, isMatch: true, ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Confirmed);
        task.IsItemConfirmed.Should().BeTrue();
    }

    [Fact]
    public void ResolveException_Should_ResetToSuggested_AndClearConfirmations()
    {
        var task = CreateDirected();
        task.RecordBinConfirmation(Guid.NewGuid(), isMatch: false, ActorId);

        task.ResolveException(ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Suggested);
        task.ExceptionReason.Should().BeNull();
        task.ConfirmedBinId.Should().BeNull();
        task.IsItemConfirmed.Should().BeFalse();
    }

    [Fact]
    public void ResolveException_Should_Throw_When_NotInException()
    {
        var task = CreateDirected();

        var act = () => task.ResolveException(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PUT_AWAY_NOT_IN_EXCEPTION");
    }

    [Fact]
    public void Complete_Should_Throw_When_NotConfirmed()
    {
        var task = CreateDirected();

        var act = () => task.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PUT_AWAY_NOT_CONFIRMED");
    }

    [Fact]
    public void Complete_Should_Succeed_WhenConfirmed()
    {
        var task = CreateDirected();
        task.RecordBinConfirmation(SuggestedBinId, isMatch: true, ActorId);
        task.RecordItemConfirmation(null, null, null, isMatch: true, ActorId);

        task.Complete(ActorId);

        task.Status.Should().Be(PutAwayTaskStatus.Completed);
    }

    [Fact]
    public void RecordBinConfirmation_Should_Throw_When_NotConfirmable()
    {
        var task = CreateDirected();
        task.RecordBinConfirmation(Guid.NewGuid(), isMatch: false, ActorId);

        var act = () => task.RecordBinConfirmation(SuggestedBinId, isMatch: true, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PUT_AWAY_NOT_CONFIRMABLE");
    }
}
