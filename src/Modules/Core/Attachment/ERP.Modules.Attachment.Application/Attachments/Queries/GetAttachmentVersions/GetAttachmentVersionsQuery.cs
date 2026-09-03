using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Attachment.Application.Attachments.Dtos;
using ERP.Modules.Attachment.Application.Attachments.Mapping;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Attachment.Application.Attachments.Queries.GetAttachmentVersions;

public sealed record GetAttachmentVersionsQuery(Guid AttachmentId) : IQuery<IReadOnlyList<AttachmentVersionDto>>;

public sealed class GetAttachmentVersionsQueryHandler(IAttachmentRepository attachmentRepository)
    : IRequestHandler<GetAttachmentVersionsQuery, IReadOnlyList<AttachmentVersionDto>>
{
    public async Task<IReadOnlyList<AttachmentVersionDto>> Handle(GetAttachmentVersionsQuery request, CancellationToken cancellationToken)
    {
        var attachment = await attachmentRepository.GetByIdAsync(request.AttachmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Attachment", request.AttachmentId);

        return attachment.Versions.OrderBy(v => v.VersionNumber).Select(v => v.ToDto()).ToList();
    }
}
