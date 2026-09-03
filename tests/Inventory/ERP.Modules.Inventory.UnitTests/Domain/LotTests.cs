using ERP.Modules.Inventory.Domain.Lots;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class LotTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private static LotAggregate CreateLot(string lotNumber = "LOT-1") =>
        LotAggregate.Create(TenantId, CompanyId, ProductId, lotNumber, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", "remark", ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus()
    {
        var lot = CreateLot();

        lot.Status.Should().Be(LotStatus.Active);
        lot.LotNumber.Should().Be("LOT-1");
        lot.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "LotCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_LotNumberMissing() =>
        FluentActions.Invoking(() => LotAggregate.Create(TenantId, CompanyId, ProductId, " ", null, null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("LOT_NUMBER_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_ProductMissing() =>
        FluentActions.Invoking(() => LotAggregate.Create(TenantId, CompanyId, Guid.Empty, "LOT-1", null, null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("LOT_PRODUCT_REQUIRED");

    [Fact]
    public void UpdateDetails_Should_OverwriteFields()
    {
        var lot = CreateLot();

        lot.UpdateDetails(new DateOnly(2026, 2, 1), new DateOnly(2027, 2, 1), "SUP-2", "updated", ActorId);

        lot.ManufacturingDate.Should().Be(new DateOnly(2026, 2, 1));
        lot.ExpirationDate.Should().Be(new DateOnly(2027, 2, 1));
        lot.SupplierLotNumber.Should().Be("SUP-2");
        lot.Remark.Should().Be("updated");
    }

    [Fact]
    public void Quarantine_Then_Release_Should_RoundTrip()
    {
        var lot = CreateLot();

        lot.Quarantine(ActorId);
        lot.Status.Should().Be(LotStatus.Quarantined);
        lot.DomainEvents.Should().Contain(e => e.GetType().Name == "LotQuarantined");

        lot.Release(ActorId);
        lot.Status.Should().Be(LotStatus.Active);
        lot.DomainEvents.Should().Contain(e => e.GetType().Name == "LotReleased");
    }

    [Fact]
    public void Quarantine_Should_Throw_When_NotActive()
    {
        var lot = CreateLot();
        lot.Quarantine(ActorId);

        FluentActions.Invoking(() => lot.Quarantine(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("LOT_INVALID_TRANSITION");
    }

    [Fact]
    public void Release_Should_Throw_When_NotQuarantined() =>
        FluentActions.Invoking(() => CreateLot().Release(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("LOT_INVALID_TRANSITION");

    [Theory]
    [InlineData(LotStatus.Active)]
    [InlineData(LotStatus.Quarantined)]
    public void Recall_Should_Succeed_From_ActiveOrQuarantined(LotStatus status)
    {
        var lot = CreateLot();
        if (status == LotStatus.Quarantined)
        {
            lot.Quarantine(ActorId);
        }

        lot.Recall(ActorId);

        lot.Status.Should().Be(LotStatus.Recalled);
        lot.DomainEvents.Should().Contain(e => e.GetType().Name == "LotRecalled");
    }

    [Fact]
    public void Recall_Should_Throw_When_AlreadyRecalled()
    {
        var lot = CreateLot();
        lot.Recall(ActorId);

        FluentActions.Invoking(() => lot.Recall(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("LOT_INVALID_TRANSITION");
    }

    [Theory]
    [InlineData(LotStatus.Active)]
    [InlineData(LotStatus.Quarantined)]
    public void Expire_Should_Succeed_From_ActiveOrQuarantined(LotStatus status)
    {
        var lot = CreateLot();
        if (status == LotStatus.Quarantined)
        {
            lot.Quarantine(ActorId);
        }

        lot.Expire(ActorId);

        lot.Status.Should().Be(LotStatus.Expired);
        lot.DomainEvents.Should().Contain(e => e.GetType().Name == "LotExpired");
    }

    [Theory]
    [InlineData(LotStatus.Recalled)]
    [InlineData(LotStatus.Expired)]
    public void Close_Should_Succeed_From_RecalledOrExpired(LotStatus status)
    {
        var lot = CreateLot();
        if (status == LotStatus.Recalled)
        {
            lot.Recall(ActorId);
        }
        else
        {
            lot.Expire(ActorId);
        }

        lot.Close(ActorId);

        lot.Status.Should().Be(LotStatus.Closed);
        lot.DomainEvents.Should().Contain(e => e.GetType().Name == "LotClosed");
    }

    [Fact]
    public void Close_Should_Throw_When_Active() =>
        FluentActions.Invoking(() => CreateLot().Close(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("LOT_INVALID_TRANSITION");

    [Fact]
    public void Recall_Should_Throw_When_AlreadyClosed()
    {
        var lot = CreateLot();
        lot.Recall(ActorId);
        lot.Close(ActorId);

        FluentActions.Invoking(() => lot.Recall(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("LOT_INVALID_TRANSITION");
    }
}
