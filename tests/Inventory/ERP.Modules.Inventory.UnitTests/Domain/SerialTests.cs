using ERP.Modules.Inventory.Domain.Serials;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class SerialTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid LotId = Guid.NewGuid();
    private static readonly Guid BatchId = Guid.NewGuid();

    private static SerialAggregate CreateSerial(string serialNumber = "SN-1") =>
        SerialAggregate.Create(TenantId, CompanyId, ProductId, serialNumber, LotId, BatchId, "remark", ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus()
    {
        var serial = CreateSerial();

        serial.Status.Should().Be(SerialStatus.Active);
        serial.SerialNumber.Should().Be("SN-1");
        serial.LotId.Should().Be(LotId);
        serial.BatchId.Should().Be(BatchId);
        serial.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SerialCreated");
    }

    [Fact]
    public void Create_Should_Succeed_WithNoLotOrBatch()
    {
        var serial = SerialAggregate.Create(TenantId, CompanyId, ProductId, "SN-NONE", null, null, null, ActorId);

        serial.LotId.Should().BeNull();
        serial.BatchId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_Throw_When_SerialNumberMissing() =>
        FluentActions.Invoking(() => SerialAggregate.Create(TenantId, CompanyId, ProductId, " ", null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("SERIAL_NUMBER_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_ProductMissing() =>
        FluentActions.Invoking(() => SerialAggregate.Create(TenantId, CompanyId, Guid.Empty, "SN-1", null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("SERIAL_PRODUCT_REQUIRED");

    [Fact]
    public void UpdateDetails_Should_OverwriteFields_IncludingLotAndBatchId()
    {
        var serial = CreateSerial();
        var newLotId = Guid.NewGuid();
        var newBatchId = Guid.NewGuid();

        serial.UpdateDetails(newLotId, newBatchId, "updated", ActorId);

        serial.LotId.Should().Be(newLotId);
        serial.BatchId.Should().Be(newBatchId);
        serial.Remark.Should().Be("updated");
    }

    [Fact]
    public void UpdateDetails_Should_AllowUnlinkingLotAndBatch()
    {
        var serial = CreateSerial();

        serial.UpdateDetails(null, null, null, ActorId);

        serial.LotId.Should().BeNull();
        serial.BatchId.Should().BeNull();
    }

    [Fact]
    public void Quarantine_Then_Release_Should_RoundTrip()
    {
        var serial = CreateSerial();

        serial.Quarantine(ActorId);
        serial.Status.Should().Be(SerialStatus.Quarantined);
        serial.DomainEvents.Should().Contain(e => e.GetType().Name == "SerialQuarantined");

        serial.Release(ActorId);
        serial.Status.Should().Be(SerialStatus.Active);
        serial.DomainEvents.Should().Contain(e => e.GetType().Name == "SerialReleased");
    }

    [Fact]
    public void Quarantine_Should_Throw_When_NotActive()
    {
        var serial = CreateSerial();
        serial.Quarantine(ActorId);

        FluentActions.Invoking(() => serial.Quarantine(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SERIAL_INVALID_TRANSITION");
    }

    [Fact]
    public void Release_Should_Throw_When_NotQuarantined() =>
        FluentActions.Invoking(() => CreateSerial().Release(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SERIAL_INVALID_TRANSITION");

    [Theory]
    [InlineData(SerialStatus.Active)]
    [InlineData(SerialStatus.Quarantined)]
    public void Recall_Should_Succeed_From_ActiveOrQuarantined(SerialStatus status)
    {
        var serial = CreateSerial();
        if (status == SerialStatus.Quarantined)
        {
            serial.Quarantine(ActorId);
        }

        serial.Recall(ActorId);

        serial.Status.Should().Be(SerialStatus.Recalled);
        serial.DomainEvents.Should().Contain(e => e.GetType().Name == "SerialRecalled");
    }

    [Theory]
    [InlineData(SerialStatus.Active)]
    [InlineData(SerialStatus.Quarantined)]
    public void Expire_Should_Succeed_From_ActiveOrQuarantined(SerialStatus status)
    {
        var serial = CreateSerial();
        if (status == SerialStatus.Quarantined)
        {
            serial.Quarantine(ActorId);
        }

        serial.Expire(ActorId);

        serial.Status.Should().Be(SerialStatus.Expired);
        serial.DomainEvents.Should().Contain(e => e.GetType().Name == "SerialExpired");
    }

    [Theory]
    [InlineData(SerialStatus.Recalled)]
    [InlineData(SerialStatus.Expired)]
    public void Close_Should_Succeed_From_RecalledOrExpired(SerialStatus status)
    {
        var serial = CreateSerial();
        if (status == SerialStatus.Recalled)
        {
            serial.Recall(ActorId);
        }
        else
        {
            serial.Expire(ActorId);
        }

        serial.Close(ActorId);

        serial.Status.Should().Be(SerialStatus.Closed);
        serial.DomainEvents.Should().Contain(e => e.GetType().Name == "SerialClosed");
    }

    [Fact]
    public void Close_Should_Throw_When_Active() =>
        FluentActions.Invoking(() => CreateSerial().Close(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SERIAL_INVALID_TRANSITION");

    [Fact]
    public void Recall_Should_Throw_When_AlreadyClosed()
    {
        var serial = CreateSerial();
        serial.Recall(ActorId);
        serial.Close(ActorId);

        FluentActions.Invoking(() => serial.Recall(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("SERIAL_INVALID_TRANSITION");
    }
}
