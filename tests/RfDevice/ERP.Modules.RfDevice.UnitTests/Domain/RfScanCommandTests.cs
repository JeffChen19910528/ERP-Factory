using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.UnitTests.Domain;

public class RfScanCommandTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();
    private static readonly Guid SessionId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static RfScanCommandAggregate CreateCommand(Guid? targetEntityId = null) =>
        RfScanCommandAggregate.Receive(
            TenantId, CompanyId, DeviceId, SessionId, Guid.NewGuid(), "4006381333931", RfScanSymbology.Ean13, "MasterData.Product",
            targetEntityId, ActorId);

    [Fact]
    public void Receive_Should_SetReceivedStatus()
    {
        var command = CreateCommand();

        command.Status.Should().Be(RfScanCommandStatus.Received);
        command.RawValue.Should().Be("4006381333931");
    }

    [Fact]
    public void Receive_Should_StoreOptionalTargetEntityId()
    {
        var targetEntityId = Guid.NewGuid();

        var command = CreateCommand(targetEntityId);

        command.TargetEntityId.Should().Be(targetEntityId);
    }

    [Fact]
    public void Receive_Should_Throw_When_DeviceIdEmpty()
    {
        var act = () => RfScanCommandAggregate.Receive(TenantId, CompanyId, Guid.Empty, SessionId, Guid.NewGuid(), "value", RfScanSymbology.Ean13, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RF_SCAN_COMMAND_DEVICE_REQUIRED");
    }

    [Fact]
    public void Receive_Should_Throw_When_RawValueMissing()
    {
        var act = () => RfScanCommandAggregate.Receive(TenantId, CompanyId, DeviceId, SessionId, Guid.NewGuid(), "", RfScanSymbology.Ean13, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RF_SCAN_COMMAND_RAW_VALUE_REQUIRED");
    }

    [Fact]
    public void MarkParsedAndDispatched_Should_CopyFieldsAndReachDispatched()
    {
        var command = CreateCommand();
        var fields = new Dictionary<string, string> { ["Value"] = "4006381333931" };

        command.MarkParsedAndDispatched(fields, ActorId);

        command.Status.Should().Be(RfScanCommandStatus.Dispatched);
        command.ParsedFields.Should().ContainSingle(f => f.Key == "Value" && f.Value == "4006381333931");
    }

    [Fact]
    public void MarkFailed_Should_SetFailureReason()
    {
        var command = CreateCommand();

        command.MarkFailed("Invalid check digit", ActorId);

        command.Status.Should().Be(RfScanCommandStatus.Failed);
        command.FailureReason.Should().Be("Invalid check digit");
    }

    [Fact]
    public void MarkParsedAndDispatched_Should_Throw_When_AlreadyProcessed()
    {
        var command = CreateCommand();
        command.MarkFailed("reason", ActorId);

        var act = () => command.MarkParsedAndDispatched(new Dictionary<string, string>(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RF_SCAN_COMMAND_ALREADY_PROCESSED");
    }
}
