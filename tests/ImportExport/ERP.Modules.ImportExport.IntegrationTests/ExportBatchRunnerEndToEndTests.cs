using ERP.Modules.ImportExport.Application.ExportBatches.Services;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.ImportExport.Infrastructure.Persistence;
using ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;
using ERP.Modules.ImportExport.Infrastructure.Storage;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Infrastructure.Export;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;

namespace ERP.Modules.ImportExport.IntegrationTests;

/// <summary>
/// End-to-end proof that Export reuses Reporting Engine's own IReportDataProvider/IReportExporter
/// unchanged: ExportBatchRunner resolves a fake provider (standing in for any registered report provider,
/// e.g. the platform's real Core.AuditLog), renders a synthesized flat ReportTemplate from its declared
/// schema, and produces real CSV bytes - mirroring Reporting Engine's own ReportExecutionEndToEndTests.
/// </summary>
public class ExportBatchRunnerEndToEndTests : IDisposable
{
    private readonly ImportExportDbContextFactory _dbFactory = new();
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), "erp-importexport-export-tests", Guid.NewGuid().ToString("N"));
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private sealed class FakeAuditLikeProvider : IReportDataProvider
    {
        public const string Key = "Test.FakeAuditLog";

        public string ProviderKey => Key;

        public string DisplayName => "Fake Audit Log";

        public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportProviderSchema([new ReportColumnDefinition("ActorName", "Actor", "string")], []));

        public Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportDataResult(
                ["ActorName"],
                [new Dictionary<string, object?> { ["ActorName"] = "Alice" }, new Dictionary<string, object?> { ["ActorName"] = "Bob" }]));
    }

    [Fact]
    public async Task RunAsync_Should_ProduceCsvBytes_AndTransitionToCompleted()
    {
        var repository = new ExportBatchRepository(_dbFactory.Context);
        var unitOfWork = new ImportExportUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var storage = new LocalImportExportFileStorage(Options.Create(new ImportExportStorageOptions { RootPath = _storageRoot }));
        var providerRegistry = new ReportDataProviderRegistry([new FakeAuditLikeProvider()]);
        var exporterRegistry = new ReportExporterRegistry([new CsvReportExporter(), new ExcelReportExporter()]);

        var batch = ExportBatch.Request(TenantId, FakeAuditLikeProvider.Key, ActorId, "Alice", new Dictionary<string, string>(), ExportFileFormat.Csv, isAsync: false, notificationRecipient: null, DateTimeOffset.UtcNow);
        repository.Add(batch);
        await unitOfWork.SaveChangesAsync();

        var runner = new ExportBatchRunner(repository, providerRegistry, exporterRegistry, storage, unitOfWork);
        var bytes = await runner.RunAsync(batch.Id);

        System.Text.Encoding.UTF8.GetString(bytes).Should().Be("Actor\r\nAlice\r\nBob\r\n");

        _dbFactory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(batch.Id);
        reloaded!.Status.Should().Be(ExportBatchStatus.Completed);
        reloaded.ResultFileReference.Should().NotBeNullOrWhiteSpace();

        var downloaded = await storage.ReadAsync(reloaded.ResultFileReference!);
        downloaded.Content.Should().Equal(bytes);
    }

    [Fact]
    public async Task RunAsync_Should_TransitionToFailed_When_ProviderNotRegistered()
    {
        var repository = new ExportBatchRepository(_dbFactory.Context);
        var unitOfWork = new ImportExportUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var storage = new LocalImportExportFileStorage(Options.Create(new ImportExportStorageOptions { RootPath = _storageRoot }));
        var providerRegistry = new ReportDataProviderRegistry([new FakeAuditLikeProvider()]);
        var exporterRegistry = new ReportExporterRegistry([new CsvReportExporter()]);

        var batch = ExportBatch.Request(TenantId, "Missing.Provider", ActorId, "Alice", new Dictionary<string, string>(), ExportFileFormat.Csv, isAsync: false, notificationRecipient: null, DateTimeOffset.UtcNow);
        repository.Add(batch);
        await unitOfWork.SaveChangesAsync();

        var runner = new ExportBatchRunner(repository, providerRegistry, exporterRegistry, storage, unitOfWork);
        var act = () => runner.RunAsync(batch.Id);

        await act.Should().ThrowAsync<InvalidOperationException>();

        _dbFactory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(batch.Id);
        reloaded!.Status.Should().Be(ExportBatchStatus.Failed);
    }

    public void Dispose()
    {
        _dbFactory.Dispose();
        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }
}
