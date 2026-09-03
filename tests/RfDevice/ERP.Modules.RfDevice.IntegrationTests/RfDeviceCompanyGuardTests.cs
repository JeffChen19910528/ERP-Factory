using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Application.ScanCommands.Services;
using ERP.Modules.RfDevice.Application.Sessions.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.IntegrationTests;

public class RfDeviceCompanyGuardTests
{
    [Fact]
    public void RfDevice_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var device = RfDeviceAggregate.Register(Guid.NewGuid(), Guid.NewGuid(), "RF-1", RfDeviceType.Handheld, null, null, Guid.NewGuid());

        var act = () => device.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void RfDeviceSession_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var session = RfDeviceSession.Login(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid());

        var act = () => session.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void RfScanCommand_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var command = RfScanCommandAggregate.Receive(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "value",
            Domain.ScanCommands.RfScanSymbology.Code128, null, null, Guid.NewGuid());

        var act = () => command.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }
}
