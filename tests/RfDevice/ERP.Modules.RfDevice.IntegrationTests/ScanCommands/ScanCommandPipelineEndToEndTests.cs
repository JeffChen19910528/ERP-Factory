using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Application.ScanCommands.Commands.SubmitScanCommand;
using ERP.Modules.RfDevice.Application.ScanCommands.Commands.SyncScanCommands;
using ERP.Modules.RfDevice.Application.Sessions.Commands.LoginDevice;
using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.Modules.RfDevice.Infrastructure.Persistence;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IRfDeviceSessionRepository = global::ERP.Modules.RfDevice.Domain.Sessions.IRfDeviceSessionRepository;
using IRfScanCommandRepository = global::ERP.Modules.RfDevice.Domain.ScanCommands.IRfScanCommandRepository;

namespace ERP.Modules.RfDevice.IntegrationTests.ScanCommands;

/// <summary>
/// True end-to-end proof of the Scan Command pipeline against a real SQLite-backed repository/unit of
/// work: Submit success/failure paths (mocked IBarcodeService - the one cross-module port); idempotent
/// resubmission by ClientScanId; Sync batch partial-failure tolerance.
/// </summary>
public class ScanCommandPipelineEndToEndTests : IDisposable
{
    private readonly RfDeviceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();

    private IRfScanCommandRepository ScanRepo() => new RfScanCommandRepository(_dbFactory.Context);

    private IRfDeviceSessionRepository SessionRepo() => new RfDeviceSessionRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    private async Task<Guid> LoginAsync()
    {
        var handler = new LoginDeviceCommandHandler(SessionRepo(), new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());
        var sessionId = await handler.Handle(new LoginDeviceCommand(DeviceId, Guid.NewGuid()), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return sessionId;
    }

    [Fact]
    public async Task Submit_Should_ReachDispatched_WhenBarcodeParseSucceeds()
    {
        var sessionId = await LoginAsync();
        var barcodeService = new Mock<IBarcodeService>();
        barcodeService.Setup(s => s.ParseAsync("4006381333931", RfScanSymbology.Ean13, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(true, new Dictionary<string, string> { ["Value"] = "4006381333931" }, []));

        var handler = new SubmitScanCommandCommandHandler(
            ScanRepo(), SessionRepo(), barcodeService.Object, new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), Mock.Of<IPublisher>(), CurrentUser());

        var id = await handler.Handle(
            new SubmitScanCommandCommand(DeviceId, sessionId, Guid.NewGuid(), "4006381333931", RfScanSymbology.Ean13, "MasterData.Product"),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var scanCommand = await ScanRepo().GetByIdAsync(id);

        scanCommand!.Status.Should().Be(RfScanCommandStatus.Dispatched);
        scanCommand.ParsedFields.Should().ContainSingle(f => f.Key == "Value");
        barcodeService.Verify(s => s.ParseAsync(It.IsAny<string>(), It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Submit_Should_ReachFailed_WhenBarcodeParseReturnsInvalid()
    {
        var sessionId = await LoginAsync();
        var barcodeService = new Mock<IBarcodeService>();
        barcodeService.Setup(s => s.ParseAsync(It.IsAny<string>(), It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(false, new Dictionary<string, string>(), ["EAN13_CHECK_DIGIT_MISMATCH"]));

        var handler = new SubmitScanCommandCommandHandler(
            ScanRepo(), SessionRepo(), barcodeService.Object, new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), Mock.Of<IPublisher>(), CurrentUser());

        var id = await handler.Handle(
            new SubmitScanCommandCommand(DeviceId, sessionId, Guid.NewGuid(), "bad-value", RfScanSymbology.Ean13, null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var scanCommand = await ScanRepo().GetByIdAsync(id);

        scanCommand!.Status.Should().Be(RfScanCommandStatus.Failed);
        scanCommand.FailureReason.Should().Contain("EAN13_CHECK_DIGIT_MISMATCH");
    }

    [Fact]
    public async Task Submit_Should_BeIdempotent_ByClientScanId()
    {
        var sessionId = await LoginAsync();
        var barcodeService = new Mock<IBarcodeService>();
        barcodeService.Setup(s => s.ParseAsync(It.IsAny<string>(), It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(true, new Dictionary<string, string> { ["Value"] = "X" }, []));
        var clientScanId = Guid.NewGuid();

        var handler = new SubmitScanCommandCommandHandler(
            ScanRepo(), SessionRepo(), barcodeService.Object, new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), Mock.Of<IPublisher>(), CurrentUser());

        var firstId = await handler.Handle(new SubmitScanCommandCommand(DeviceId, sessionId, clientScanId, "value", RfScanSymbology.Code128, null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var secondId = await handler.Handle(new SubmitScanCommandCommand(DeviceId, sessionId, clientScanId, "value", RfScanSymbology.Code128, null), CancellationToken.None);

        secondId.Should().Be(firstId);
        barcodeService.Verify(s => s.ParseAsync(It.IsAny<string>(), It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Submit_Should_Throw_When_SessionNotActive()
    {
        var sessionId = await LoginAsync();
        var logoutSession = await SessionRepo().GetByIdAsync(sessionId);
        logoutSession!.End(ActorId, DateTimeOffset.UtcNow);
        SessionRepo().Update(logoutSession);
        await _dbFactory.Context.SaveChangesAsync();
        _dbFactory.Context.ChangeTracker.Clear();

        var barcodeService = new Mock<IBarcodeService>();
        var handler = new SubmitScanCommandCommandHandler(
            ScanRepo(), SessionRepo(), barcodeService.Object, new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), Mock.Of<IPublisher>(), CurrentUser());

        var act = () => handler.Handle(new SubmitScanCommandCommand(DeviceId, sessionId, Guid.NewGuid(), "value", RfScanSymbology.Code128, null), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RF_DEVICE_SESSION_NOT_ACTIVE");
    }

    [Fact]
    public async Task Sync_Should_ToleratePartialFailure_AcrossBatch()
    {
        var sessionId = await LoginAsync();
        var barcodeService = new Mock<IBarcodeService>();
        barcodeService.Setup(s => s.ParseAsync("good-1", It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(true, new Dictionary<string, string> { ["Value"] = "good-1" }, []));
        barcodeService.Setup(s => s.ParseAsync("bad", It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(false, new Dictionary<string, string>(), ["BARCODE_VALUE_INVALID"]));
        barcodeService.Setup(s => s.ParseAsync("good-2", It.IsAny<RfScanSymbology>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BarcodeParseResult(true, new Dictionary<string, string> { ["Value"] = "good-2" }, []));

        var handler = new SyncScanCommandsCommandHandler(
            ScanRepo(), SessionRepo(), barcodeService.Object, new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), Mock.Of<IPublisher>(), CurrentUser());

        var items = new[]
        {
            new SyncScanCommandItem(Guid.NewGuid(), "good-1", RfScanSymbology.Code128, null),
            new SyncScanCommandItem(Guid.NewGuid(), "bad", RfScanSymbology.Code128, null),
            new SyncScanCommandItem(Guid.NewGuid(), "good-2", RfScanSymbology.Code128, null)
        };

        var results = await handler.Handle(new SyncScanCommandsCommand(DeviceId, sessionId, items), CancellationToken.None);

        results.Should().HaveCount(3);
        results.Count(r => r.Status == "Dispatched").Should().Be(2);
        results.Count(r => r.Status == "Failed").Should().Be(1);
    }

    public void Dispose() => _dbFactory.Dispose();
}
