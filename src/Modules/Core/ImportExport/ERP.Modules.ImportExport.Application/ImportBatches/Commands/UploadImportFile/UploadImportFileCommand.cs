using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Commands.UploadImportFile;

/// <summary>
/// Stores the uploaded file (outside the web root, size/extension validated, renamed - security-standard.md)
/// and creates the Uploaded ImportBatch. Every uploaded file is treated as untrusted input: it is scanned
/// via IFileVirusScanner (a documented no-op hook in this pass, see IFileVirusScanner's doc comment) before
/// ever being written to disk, and it is never parsed here - parsing/validation is ValidateImportCommand's
/// job, kept as a separate step so an admin can inspect the Validation Report before anything commits.
/// </summary>
public sealed record UploadImportFileCommand(string EntityKey, string OriginalFileName, ImportFileFormat Format, byte[] Content) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "ImportExport";
    public string EntityName => "ImportBatch";
    public string Action => "Upload";
    public string? EntityId => EntityKey;
}

public sealed class UploadImportFileCommandValidator : AbstractValidator<UploadImportFileCommand>
{
    public UploadImportFileCommandValidator()
    {
        RuleFor(x => x.EntityKey).NotEmpty();
        RuleFor(x => x.OriginalFileName).NotEmpty();
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.Content).NotEmpty();
    }
}

public sealed class UploadImportFileCommandHandler(
    IImportableEntityProviderRegistry providerRegistry,
    IImportExportFileStorage fileStorage,
    IFileVirusScanner virusScanner,
    IImportBatchRepository importBatchRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UploadImportFileCommand, Guid>
{
    public async Task<Guid> Handle(UploadImportFileCommand request, CancellationToken cancellationToken)
    {
        if (providerRegistry.Find(request.EntityKey) is null)
        {
            throw new DomainException("IMPORT_ENTITY_KEY_NOT_REGISTERED", $"'{request.EntityKey}' is not a registered importable entity.");
        }

        var scanResult = await virusScanner.ScanAsync(request.Content, cancellationToken);
        if (!scanResult.IsClean)
        {
            throw new DomainException("IMPORT_FILE_FAILED_VIRUS_SCAN", $"Uploaded file failed the virus scan: {scanResult.ThreatName}.");
        }

        var batchId = Guid.NewGuid();
        var fileReference = await fileStorage.SaveUploadAsync(currentUser.TenantId, batchId, request.OriginalFileName, request.Format, request.Content, cancellationToken);

        var batch = ImportBatch.Upload(
            batchId, currentUser.TenantId, request.EntityKey, fileReference, request.OriginalFileName, request.Format,
            currentUser.UserId, currentUser.UserName, DateTimeOffset.UtcNow);

        importBatchRepository.Add(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return batch.Id;
    }
}
