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

namespace ERP.Modules.Attachment.Application.Attachments.Commands.UploadNewVersion;

public sealed record UploadNewVersionCommand(
    Guid AttachmentId,
    string OriginalFileName,
    string ContentType,
    byte[] Content) : ICommand<int>, IAuditableCommand
{
    public string ModuleName => "Attachment";
    public string EntityName => "Attachment";
    public string Action => "AddVersion";
    string? IAuditableCommand.EntityId => AttachmentId.ToString();
}

public sealed class UploadNewVersionCommandValidator : AbstractValidator<UploadNewVersionCommand>
{
    public UploadNewVersionCommandValidator()
    {
        RuleFor(x => x.AttachmentId).NotEmpty();
        RuleFor(x => x.OriginalFileName).NotEmpty();
        RuleFor(x => x.ContentType).NotEmpty();
        RuleFor(x => x.Content).NotEmpty();
    }
}

public sealed class UploadNewVersionCommandHandler(
    IAttachmentFileStorage fileStorage,
    IAttachmentVirusScanner virusScanner,
    IAttachmentRepository attachmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UploadNewVersionCommand, int>
{
    public async Task<int> Handle(UploadNewVersionCommand request, CancellationToken cancellationToken)
    {
        var attachment = await attachmentRepository.GetByIdAsync(request.AttachmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Attachment", request.AttachmentId);

        var scanResult = await virusScanner.ScanAsync(request.Content, cancellationToken);
        if (!scanResult.IsClean)
        {
            throw new DomainException("ATTACHMENT_FAILED_VIRUS_SCAN", $"Uploaded file failed the virus scan: {scanResult.ThreatName}.");
        }

        var nextVersionNumber = attachment.CurrentVersionNumber + 1;
        var contentHash = Convert.ToHexStringLower(SHA256.HashData(request.Content));

        var storageReference = await fileStorage.SaveAsync(
            attachment.TenantId, attachment.CompanyId, attachment.Id, nextVersionNumber,
            request.OriginalFileName, request.ContentType, request.Content, cancellationToken);

        var versionNumber = attachment.AddVersion(
            request.OriginalFileName, storageReference, request.ContentType,
            request.Content.LongLength, contentHash, currentUser.UserId, DateTimeOffset.UtcNow);

        attachmentRepository.Update(attachment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return versionNumber;
    }
}
