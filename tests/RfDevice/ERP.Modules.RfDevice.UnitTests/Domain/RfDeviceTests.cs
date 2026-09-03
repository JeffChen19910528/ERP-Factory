using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.UnitTests.Domain;

public class RfDeviceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static RfDeviceAggregate CreateDevice() =>
        RfDeviceAggregate.Register(TenantId, CompanyId, "RF-001", RfDeviceType.Handheld, "SN-1", null, ActorId);

    [Fact]
    public void Register_Should_SetRegisteredStatus()
    {
        var device = CreateDevice();

        device.Status.Should().Be(RfDeviceStatus.Registered);
        device.DeviceCode.Should().Be("RF-001");
    }

    [Fact]
    public void Register_Should_Throw_When_DeviceCodeMissing()
    {
        var act = () => RfDeviceAggregate.Register(TenantId, CompanyId, "", RfDeviceType.Handheld, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RF_DEVICE_CODE_REQUIRED");
    }

    [Fact]
    public void ActivateThenDeactivate_Should_ChangeStatus()
    {
        var device = CreateDevice();

        device.Activate(ActorId);
        device.Status.Should().Be(RfDeviceStatus.Active);

        device.Deactivate(ActorId);
        device.Status.Should().Be(RfDeviceStatus.Inactive);
    }

    [Fact]
    public void Retire_Should_BeTerminal()
    {
        var device = CreateDevice();

        device.Retire(ActorId);

        device.Status.Should().Be(RfDeviceStatus.Retired);
        var act = () => device.Activate(ActorId);
        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RF_DEVICE_RETIRED");
    }

    [Fact]
    public void AssignToUserAndWarehouse_Should_SetBothIndependently()
    {
        var device = CreateDevice();
        var userId = Guid.NewGuid();
        var warehouseId = Guid.NewGuid();

        device.AssignToUser(userId, ActorId);
        device.AssignToWarehouse(warehouseId, ActorId);

        device.AssignedToUserId.Should().Be(userId);
        device.AssignedToWarehouseId.Should().Be(warehouseId);
    }

    [Fact]
    public void Unassign_Should_ClearBoth()
    {
        var device = CreateDevice();
        device.AssignToUser(Guid.NewGuid(), ActorId);
        device.AssignToWarehouse(Guid.NewGuid(), ActorId);

        device.Unassign(ActorId);

        device.AssignedToUserId.Should().BeNull();
        device.AssignedToWarehouseId.Should().BeNull();
    }

    [Fact]
    public void AssignToUser_Should_Throw_When_Retired()
    {
        var device = CreateDevice();
        device.Retire(ActorId);

        var act = () => device.AssignToUser(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RF_DEVICE_RETIRED");
    }

    [Fact]
    public void Update_Should_ChangeSerialNumberAndRemark()
    {
        var device = CreateDevice();

        device.Update("SN-2", "note", ActorId);

        device.SerialNumber.Should().Be("SN-2");
        device.Remark.Should().Be("note");
    }
}
