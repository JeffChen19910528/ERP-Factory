using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Attachment.Application.Attachments.Commands.DeleteAttachment;

/// <summary>Soft delete only - CLAUDE.md "never hard delete business data." Physical file purge, if ever added, is a separate retention job.</summary>
public sealed record DeleteAttachmentCommand(Guid AttachmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Attachment";
    public string EntityName => "Attachment";
    public string Action => "Delete";
    string? IAuditableCommand.EntityId => AttachmentId.ToString();
}

public sealed class DeleteAttachmentCommandValidator : AbstractValidator<DeleteAttachmentCommand>
{
    public DeleteAttachmentCommandValidator()
    {
        RuleFor(x => x.AttachmentId).NotEmpty();
    }
}

public sealed class DeleteAttachmentCommandHandler(
    IAttachmentRepository attachmentRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeleteAttachmentCommand>
{
    public async Task Handle(DeleteAttachmentCommand request, CancellationToken cancellationToken)
    {
        var attachment = await attachmentRepository.GetByIdAsync(request.AttachmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Attachment", request.AttachmentId);

        attachment.Delete(currentUser.UserId);

        attachmentRepository.Update(attachment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
