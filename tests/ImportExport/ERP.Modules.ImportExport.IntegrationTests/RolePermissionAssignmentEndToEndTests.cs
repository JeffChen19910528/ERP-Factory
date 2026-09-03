using System.Text;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.CommitImport;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.RollbackImportBatch;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.UploadImportFile;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.ValidateImport;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Application.RolePermissionAssignmentProvider;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.ImportExport.Infrastructure.Parsing;
using ERP.Modules.ImportExport.Infrastructure.Persistence;
using ERP.Modules.ImportExport.Infrastructure.Persistence.Repositories;
using ERP.Modules.ImportExport.Infrastructure.Security;
using ERP.Modules.ImportExport.Infrastructure.Storage;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;

namespace ERP.Modules.ImportExport.IntegrationTests;

/// <summary>
/// True end-to-end proof of the full Import pipeline against the platform's one demonstration
/// IImportableEntityProvider (bulk Role-to-Permission assignment): upload a real CSV file -> validate
/// (including duplicate detection) -> commit (real per-row Grant calls) -> verify the grants exist ->
/// rollback (real per-row Revoke calls) -> verify they're gone. Only Permission's own MediatR handlers are
/// faked (FakePermissionSender) - every ImportExport component (file storage, parser, repositories, unit
/// of work, provider, all four commands) is the real production implementation.
/// </summary>
public class RolePermissionAssignmentEndToEndTests : IDisposable
{
    private readonly ImportExportDbContextFactory _dbFactory = new();
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), "erp-importexport-tests", Guid.NewGuid().ToString("N"));
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private readonly Guid _adminRoleId = Guid.NewGuid();
    private readonly Guid _salesRoleId = Guid.NewGuid();

    private (ISender Sender, FakePermissionSender Fixture) BuildPermissionSender()
    {
        var fixture = new FakePermissionSender(
            [(_adminRoleId, "ADMIN"), (_salesRoleId, "SALES")],
            ["Sales.Order.Read", "Sales.Order.Create"]);
        return (fixture.Build(), fixture);
    }

    private (ImportBatchRepository Repository, ImportExportUnitOfWork UnitOfWork, IImportExportFileStorage Storage, IFileParserRegistry Parsers, IImportableEntityProviderRegistry Providers)
        BuildInfrastructure(ISender permissionSender)
    {
        var repository = new ImportBatchRepository(_dbFactory.Context);
        var unitOfWork = new ImportExportUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var storage = new LocalImportExportFileStorage(Options.Create(new ImportExportStorageOptions { RootPath = _storageRoot }));
        var parsers = new FileParserRegistry([new CsvFileParser(), new ExcelFileParser()]);
        var providers = new ImportableEntityProviderRegistry([new RolePermissionAssignmentImportProvider(permissionSender)]);
        return (repository, unitOfWork, storage, parsers, providers);
    }

    [Fact]
    public async Task FullPipeline_Should_UploadValidateCommitAndRollback()
    {
        var (sender, fixture) = BuildPermissionSender();
        var (repository, unitOfWork, storage, parsers, providers) = BuildInfrastructure(sender);
        var currentUser = new FakeCurrentUserContext(TenantId, ActorId, "Alice");
        var virusScanner = new NoOpFileVirusScanner();

        var csv = "RoleCode,PermissionCode\r\nADMIN,Sales.Order.Read\r\nSALES,Sales.Order.Create\r\n";
        var content = Encoding.UTF8.GetBytes(csv);

        var uploadHandler = new UploadImportFileCommandHandler(providers, storage, virusScanner, repository, unitOfWork, currentUser);
        var batchId = await uploadHandler.Handle(new UploadImportFileCommand(RolePermissionAssignmentImportProvider.Key, "roles.csv", ImportFileFormat.Csv, content), CancellationToken.None);

        // Each simulated request clears the tracker first, mirroring production where each HTTP request
        // gets its own scoped DbContext - reusing one tracked instance across sequential SaveChanges calls
        // (without reloading) is not how the framework is actually invoked and defeats the RowVersion
        // concurrency token's optimistic-locking semantics.
        _dbFactory.Context.ChangeTracker.Clear();
        var validateHandler = new ValidateImportCommandHandler(repository, providers, storage, parsers, unitOfWork);
        var report = await validateHandler.Handle(new ValidateImportCommand(batchId), CancellationToken.None);

        report.TotalRowCount.Should().Be(2);
        report.ValidRowCount.Should().Be(2);
        report.InvalidRowCount.Should().Be(0);

        _dbFactory.Context.ChangeTracker.Clear();
        var commitHandler = new CommitImportCommandHandler(repository, providers, storage, parsers, unitOfWork, currentUser);
        var committed = await commitHandler.Handle(new CommitImportCommand(batchId), CancellationToken.None);

        committed.Status.Should().Be(nameof(ImportBatchStatus.Committed));
        committed.CommittedRowCount.Should().Be(2);
        committed.FailedRowCount.Should().Be(0);
        fixture.HasGrant(_adminRoleId, "Sales.Order.Read").Should().BeTrue();
        fixture.HasGrant(_salesRoleId, "Sales.Order.Create").Should().BeTrue();

        _dbFactory.Context.ChangeTracker.Clear();
        var rollbackHandler = new RollbackImportBatchCommandHandler(repository, providers, unitOfWork, currentUser);
        var rolledBack = await rollbackHandler.Handle(new RollbackImportBatchCommand(batchId), CancellationToken.None);

        rolledBack.Status.Should().Be(nameof(ImportBatchStatus.RolledBack));
        fixture.HasGrant(_adminRoleId, "Sales.Order.Read").Should().BeFalse();
        fixture.HasGrant(_salesRoleId, "Sales.Order.Create").Should().BeFalse();
    }

    [Fact]
    public async Task Validate_Should_DetectWithinFileDuplicates_AndAgainstExistingGrant()
    {
        var (sender, fixture) = BuildPermissionSender();
        var (repository, unitOfWork, storage, parsers, providers) = BuildInfrastructure(sender);
        var currentUser = new FakeCurrentUserContext(TenantId, ActorId, "Alice");
        var virusScanner = new NoOpFileVirusScanner();

        // First commit ADMIN/Sales.Order.Read once so the second file's identical row is an existing-duplicate.
        var seedCsv = Encoding.UTF8.GetBytes("RoleCode,PermissionCode\r\nADMIN,Sales.Order.Read\r\n");
        var seedUploadHandler = new UploadImportFileCommandHandler(providers, storage, virusScanner, repository, unitOfWork, currentUser);
        var seedBatchId = await seedUploadHandler.Handle(new UploadImportFileCommand(RolePermissionAssignmentImportProvider.Key, "seed.csv", ImportFileFormat.Csv, seedCsv), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var validateHandler = new ValidateImportCommandHandler(repository, providers, storage, parsers, unitOfWork);
        await validateHandler.Handle(new ValidateImportCommand(seedBatchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var commitHandler = new CommitImportCommandHandler(repository, providers, storage, parsers, unitOfWork, currentUser);
        await commitHandler.Handle(new CommitImportCommand(seedBatchId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        // Now validate a second file with a within-file duplicate AND a duplicate-against-existing row.
        var csv = "RoleCode,PermissionCode\r\nADMIN,Sales.Order.Read\r\nSALES,Sales.Order.Create\r\nSALES,Sales.Order.Create\r\n";
        var content = Encoding.UTF8.GetBytes(csv);
        var uploadHandler = new UploadImportFileCommandHandler(providers, storage, virusScanner, repository, unitOfWork, currentUser);
        var batchId = await uploadHandler.Handle(new UploadImportFileCommand(RolePermissionAssignmentImportProvider.Key, "roles.csv", ImportFileFormat.Csv, content), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var report = await validateHandler.Handle(new ValidateImportCommand(batchId), CancellationToken.None);

        report.TotalRowCount.Should().Be(3);
        report.Rows.Single(r => r.RowNumber == 1).IsDuplicateWithExisting.Should().BeTrue();
        report.Rows.Single(r => r.RowNumber == 2).IsDuplicateWithinFile.Should().BeFalse();
        report.Rows.Single(r => r.RowNumber == 3).IsDuplicateWithinFile.Should().BeTrue();
        report.ValidRowCount.Should().Be(1);
    }

    [Fact]
    public async Task Validate_Should_Reject_WrongColumnSchema()
    {
        var (sender, _) = BuildPermissionSender();
        var (repository, unitOfWork, storage, parsers, providers) = BuildInfrastructure(sender);
        var currentUser = new FakeCurrentUserContext(TenantId, ActorId, "Alice");
        var virusScanner = new NoOpFileVirusScanner();

        var csv = "WrongColumn,AnotherColumn\r\nX,Y\r\n";
        var content = Encoding.UTF8.GetBytes(csv);
        var uploadHandler = new UploadImportFileCommandHandler(providers, storage, virusScanner, repository, unitOfWork, currentUser);
        var batchId = await uploadHandler.Handle(new UploadImportFileCommand(RolePermissionAssignmentImportProvider.Key, "bad.csv", ImportFileFormat.Csv, content), CancellationToken.None);

        var validateHandler = new ValidateImportCommandHandler(repository, providers, storage, parsers, unitOfWork);
        var act = () => validateHandler.Handle(new ValidateImportCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();

        _dbFactory.Context.ChangeTracker.Clear();
        var reloaded = await repository.GetByIdAsync(batchId);
        reloaded!.Status.Should().Be(ImportBatchStatus.Failed);
    }

    [Fact]
    public async Task Validate_Should_Reject_MalformedFile()
    {
        var (sender, _) = BuildPermissionSender();
        var (repository, unitOfWork, storage, parsers, providers) = BuildInfrastructure(sender);
        var currentUser = new FakeCurrentUserContext(TenantId, ActorId, "Alice");
        var virusScanner = new NoOpFileVirusScanner();

        // An empty upload is rejected at Upload time by the command validator (NotEmpty), so a
        // whitespace-only file is used instead to reach Validate's own malformed-file parse failure.
        var content = Encoding.UTF8.GetBytes("   ");

        var uploadHandler = new UploadImportFileCommandHandler(providers, storage, virusScanner, repository, unitOfWork, currentUser);
        var batchId = await uploadHandler.Handle(new UploadImportFileCommand(RolePermissionAssignmentImportProvider.Key, "empty.csv", ImportFileFormat.Csv, content), CancellationToken.None);

        var validateHandler = new ValidateImportCommandHandler(repository, providers, storage, parsers, unitOfWork);
        var act = () => validateHandler.Handle(new ValidateImportCommand(batchId), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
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
