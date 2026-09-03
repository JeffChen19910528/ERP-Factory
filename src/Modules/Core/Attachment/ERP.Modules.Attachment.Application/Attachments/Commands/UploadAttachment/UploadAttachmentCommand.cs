using System.Security.Cryptography;
using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Attachment.Application.Storage;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Attachment.Application.Attachments.Commands.UploadAttachment;

/// <summary>
/// Every uploaded file is treated as untrusted input: scanned via IAttachmentVirusScanner (a documented
/// no-op hook in this pass) before ever being written to disk, hashed (SHA-256) for later integrity
/// verification on download, then persisted as version 1 of a new Attachment.
/// </summary>
public sealed record UploadAttachmentCommand(
    string EntityType,
    Guid TargetEntityId,
    string OriginalFileName,
    string ContentType,
    byte[] Content,
    string? Description) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Attachment";
    public string EntityName => "Attachment";
    public string Action => "Upload";
    string? IAuditableCommand.EntityId => TargetEntityId.ToString();
}

public sealed class UploadAttachmentCommandValidator : AbstractValidator<UploadAttachmentCommand>
{
    public UploadAttachmentCommandValidator()
    {
        RuleFor(x => x.EntityType).NotEmpty();
        RuleFor(x => x.TargetEntityId).NotEmpty();
        RuleFor(x => x.OriginalFileName).NotEmpty();
        RuleFor(x => x.ContentType).NotEmpty();
        RuleFor(x => x.Content).NotEmpty();
    }
}

public sealed class UploadAttachmentCommandHandler(
    IAttachmentFileStorage fileStorage,
    IAttachmentVirusScanner virusScanner,
    IAttachmentRepository attachmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UploadAttachmentCommand, Guid>
{
    public async Task<Guid> Handle(UploadAttachmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.CompanyId
            ?? throw new DomainException("ATTACHMENT_COMPANY_REQUIRED", "The current user has no active company context.");

        var scanResult = await virusScanner.ScanAsync(request.Content, cancellationToken);
        if (!scanResult.IsClean)
        {
            throw new DomainException("ATTACHMENT_FAILED_VIRUS_SCAN", $"Uploaded file failed the virus scan: {scanResult.ThreatName}.");
        }

        var attachmentId = Guid.NewGuid();
        var contentHash = Convert.ToHexStringLower(SHA256.HashData(request.Content));

        var storageReference = await fileStorage.SaveAsync(
            currentUser.TenantId, companyId, attachmentId, versionNumber: 1,
            request.OriginalFileName, request.ContentType, request.Content, cancellationToken);

        var attachment = AttachmentFile.Upload(
            attachmentId, currentUser.TenantId, companyId, request.EntityType, request.TargetEntityId,
            request.OriginalFileName, request.Description, storageReference, request.ContentType,
            request.Content.LongLength, contentHash, currentUser.UserId, DateTimeOffset.UtcNow);

        attachmentRepository.Add(attachment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return attachment.Id;
    }
}
