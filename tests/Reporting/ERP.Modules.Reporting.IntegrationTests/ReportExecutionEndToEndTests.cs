using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Application.ReportExecutions.Services;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Infrastructure.Export;
using ERP.Modules.Reporting.Infrastructure.Persistence;
using ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;
using ERP.Modules.Reporting.Infrastructure.Storage;
using ERP.BuildingBlocks.Application.Events;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ERP.Modules.Reporting.IntegrationTests;

/// <summary>
/// End-to-end proof of RunReportCommand's full path: ReportDefinition -> IReportDataProvider ->
/// ReportTemplate render -> IReportExporter -> exported bytes, wired through the real SQLite-backed
/// repositories/UnitOfWork and the real CsvReportExporter/FileSystemReportResultStorage (only the domain
/// data source is faked, since it stands in for any future module's provider).
/// </summary>
public class ReportExecutionEndToEndTests : IDisposable
{
    private readonly ReportingDbContextFactory _factory = new();
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), "erp-reporting-tests", Guid.NewGuid().ToString("N"));
    private static readonly Guid ActorId = Guid.NewGuid();

    private sealed class FakeAuditLikeProvider : IReportDataProvider
    {
        public string ProviderKey => "Test.Fake";

        public string DisplayName => "Fake";

        public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportProviderSchema(
                [new ReportColumnDefinition("ActorName", "Actor", "string")],
                [new ReportParameterDefinition("entityName", ReportParameterType.String, Required: false, null)]));

        public Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ReportDataResult(
                ["ActorName"],
                [new Dictionary<string, object?> { ["ActorName"] = "Alice" }, new Dictionary<string, object?> { ["ActorName"] = "Bob" }]));
    }

    [Fact]
    public async Task RunAsync_Should_ProduceCsvBytes_AndTransitionExecutionToCompleted()
    {
        var tenantId = Guid.NewGuid();
        var definitionRepository = new ReportDefinitionRepository(_factory.Context);
        var executionRepository = new ReportExecutionRepository(_factory.Context);
        var unitOfWork = new ReportingUnitOfWork(_factory.Context, Mock.Of<IPublisher>());

        var template = new ReportTemplate([new ReportTemplateColumn("ActorName", "Actor", 1)]);
        var definition = ReportDefinition.Create(tenantId, "fake-report", "Fake Report", null, "Test.Fake", template, ActorId);
        definition.Activate(ActorId);
        definitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync();

        var execution = ReportExecution.Request(
            tenantId, definition.Id, ActorId, "Alice", new Dictionary<string, string>(), ReportOutputFormat.Csv,
            isScheduled: false, notificationRecipient: null, DateTimeOffset.UtcNow);
        executionRepository.Add(execution);
        await unitOfWork.SaveChangesAsync();

        var providerRegistry = new ReportDataProviderRegistry([new FakeAuditLikeProvider()]);
        var exporterRegistry = new ReportExporterRegistry([new CsvReportExporter(), new ExcelReportExporter(), new PdfReportExporter()]);
        var storage = new FileSystemReportResultStorage(Options.Create(new ReportingStorageOptions { RootPath = _storageRoot }));

        var runner = new ReportExecutionRunner(executionRepository, definitionRepository, providerRegistry, exporterRegistry, storage, unitOfWork);

        var bytes = await runner.RunAsync(execution.Id);

        System.Text.Encoding.UTF8.GetString(bytes).Should().Be("Actor\r\nAlice\r\nBob\r\n");

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await executionRepository.GetByIdAsync(execution.Id);
        reloaded!.Status.Should().Be(ReportExecutionStatus.Completed);
        reloaded.ResultFileReference.Should().NotBeNullOrWhiteSpace();

        var downloaded = await storage.ReadAsync(reloaded.ResultFileReference!);
        downloaded.Content.Should().Equal(bytes);
    }

    [Fact]
    public async Task RunAsync_Should_TransitionToFailed_When_ProviderThrows()
    {
        var tenantId = Guid.NewGuid();
        var definitionRepository = new ReportDefinitionRepository(_factory.Context);
        var executionRepository = new ReportExecutionRepository(_factory.Context);
        var unitOfWork = new ReportingUnitOfWork(_factory.Context, Mock.Of<IPublisher>());

        var template = new ReportTemplate([new ReportTemplateColumn("ActorName", "Actor", 1)]);
        var definition = ReportDefinition.Create(tenantId, "fake-report", "Fake Report", null, "Missing.Provider", template, ActorId);
        definition.Activate(ActorId);
        definitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync();

        var execution = ReportExecution.Request(
            tenantId, definition.Id, ActorId, "Alice", new Dictionary<string, string>(), ReportOutputFormat.Csv,
            isScheduled: false, notificationRecipient: null, DateTimeOffset.UtcNow);
        executionRepository.Add(execution);
        await unitOfWork.SaveChangesAsync();

        var providerRegistry = new ReportDataProviderRegistry([new FakeAuditLikeProvider()]);
        var exporterRegistry = new ReportExporterRegistry([new CsvReportExporter()]);
        var storage = new FileSystemReportResultStorage(Options.Create(new ReportingStorageOptions { RootPath = _storageRoot }));

        var runner = new ReportExecutionRunner(executionRepository, definitionRepository, providerRegistry, exporterRegistry, storage, unitOfWork);

        var act = () => runner.RunAsync(execution.Id);

        await act.Should().ThrowAsync<InvalidOperationException>();

        _factory.Context.ChangeTracker.Clear();
        var reloaded = await executionRepository.GetByIdAsync(execution.Id);
        reloaded!.Status.Should().Be(ReportExecutionStatus.Failed);
        reloaded.ErrorMessage.Should().NotBeNullOrWhiteSpace();
    }

    public void Dispose()
    {
        _factory.Dispose();
        if (Directory.Exists(_storageRoot))
        {
            Directory.Delete(_storageRoot, recursive: true);
        }
    }
}
