using System.Text;
using ERP.Modules.Attachment.Application.Attachments.Commands.DeleteAttachment;
using ERP.Modules.Attachment.Application.Attachments.Commands.UploadAttachment;
using ERP.Modules.Attachment.Application.Attachments.Commands.UploadNewVersion;
using ERP.Modules.Attachment.Application.Attachments.Queries.DownloadAttachment;
using ERP.Modules.Attachment.Infrastructure.Persistence;
using ERP.Modules.Attachment.Infrastructure.Persistence.Repositories;
using ERP.Modules.Attachment.Infrastructure.Security;
using ERP.Modules.Attachment.Infrastructure.Storage;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;

namespace ERP.Modules.Attachment.IntegrationTests;

/// <summary>
/// True end-to-end proof of the full Attachment pipeline: upload -> new version -> download (with hash
/// verification) -> delete, against real production components (repository, unit of work, local file
/// storage, virus-scan hook). Proves the association contract Purchase's future RFQ/Purchase Order
/// aggregates will consume, the same way ImportExport proved its provider seam against Core.AuditLog
/// before any business module used it.
/// </summary>
public class AttachmentPipelineEndToEndTests : IDisposable
{
    private readonly AttachmentDbContextFactory _dbFactory = new();
    private readonly string _storageRoot = Path.Combine(Path.GetTempPath(), "erp-attachment-tests", Guid.NewGuid().ToString("N"));
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private (AttachmentRepository Repository, AttachmentUnitOfWork UnitOfWork, LocalAttachmentFileStorage Storage, NoOpAttachmentVirusScanner Scanner, FakeCurrentUserContext CurrentUser) BuildInfrastructure()
    {
        var repository = new AttachmentRepository(_dbFactory.Context);
        var unitOfWork = new AttachmentUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var storage = new LocalAttachmentFileStorage(Options.Create(new AttachmentStorageOptions { RootPath = _storageRoot }));
        var scanner = new NoOpAttachmentVirusScanner();
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        return (repository, unitOfWork, storage, scanner, currentUser);
    }

    [Theory]
    [InlineData("Purchase.PurchaseRequest")]
    [InlineData("Purchase.Rfq")]
    [InlineData("Purchase.SupplierQuotation")]
    [InlineData("Purchase.PurchaseOrder")]
    [InlineData("Purchase.GoodsReceipt")]
    [InlineData("Purchase.PurchaseReturn")]
    [InlineData("Sales.SalesOrder")]
    [InlineData("MasterData.Customer")]
    [InlineData("MasterData.Supplier")]
    [InlineData("WarehouseManagement.Bin")]
    [InlineData("WarehouseManagement.WarehouseTask")]
    public async Task FullPipeline_Should_UploadAddVersionDownloadAndDelete(string entityType)
    {
        var (repository, unitOfWork, storage, scanner, currentUser) = BuildInfrastructure();
        var entityId = Guid.NewGuid();

        var uploadHandler = new UploadAttachmentCommandHandler(storage, scanner, repository, unitOfWork, currentUser);
        var attachmentId = await uploadHandler.Handle(
            new UploadAttachmentCommand(entityType, entityId, "quote.pdf", "application/pdf", Encoding.UTF8.GetBytes("version-1-content"), "Initial upload"),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var versionHandler = new UploadNewVersionCommandHandler(storage, scanner, repository, unitOfWork, currentUser);
        var versionNumber = await versionHandler.Handle(
            new UploadNewVersionCommand(attachmentId, "quote-v2.pdf", "application/pdf", Encoding.UTF8.GetBytes("version-2-content")),
            CancellationToken.None);

        versionNumber.Should().Be(2);

        _dbFactory.Context.ChangeTracker.Clear();
        var downloadHandler = new DownloadAttachmentQueryHandler(repository, storage);
        var currentFile = await downloadHandler.Handle(new DownloadAttachmentQuery(attachmentId, null), CancellationToken.None);
        Encoding.UTF8.GetString(currentFile.Content).Should().Be("version-2-content");

        var firstFile = await downloadHandler.Handle(new DownloadAttachmentQuery(attachmentId, 1), CancellationToken.None);
        Encoding.UTF8.GetString(firstFile.Content).Should().Be("version-1-content");

        _dbFactory.Context.ChangeTracker.Clear();
        var deleteHandler = new DeleteAttachmentCommandHandler(repository, unitOfWork, currentUser);
        await deleteHandler.Handle(new DeleteAttachmentCommand(attachmentId), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var (items, totalCount) = await repository.GetByEntityAsync(TenantId, CompanyId, entityType, entityId, page: 1, pageSize: 20);
        totalCount.Should().Be(0);
        items.Should().BeEmpty();
    }

    /// <summary>Hash Verification (docs/architecture.md's File Storage section): tampering with the stored bytes after upload must be detected on download, not silently served.</summary>
    [Fact]
    public async Task Download_Should_ThrowIntegrityException_When_StoredContentTampered()
    {
        var (repository, unitOfWork, storage, scanner, currentUser) = BuildInfrastructure();

        var uploadHandler = new UploadAttachmentCommandHandler(storage, scanner, repository, unitOfWork, currentUser);
        var attachmentId = await uploadHandler.Handle(
            new UploadAttachmentCommand("Purchase.Rfq", Guid.NewGuid(), "quote.pdf", "application/pdf", Encoding.UTF8.GetBytes("original-content"), null),
            CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var attachment = await repository.GetByIdAsync(attachmentId);
        var storedPath = Path.Combine(_storageRoot, attachment!.CurrentVersion.StorageReference);
        await File.WriteAllTextAsync(storedPath, "tampered-content");

        var downloadHandler = new DownloadAttachmentQueryHandler(repository, storage);
        var act = () => downloadHandler.Handle(new DownloadAttachmentQuery(attachmentId, null), CancellationToken.None);

        await act.Should().ThrowAsync<AttachmentIntegrityException>();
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
