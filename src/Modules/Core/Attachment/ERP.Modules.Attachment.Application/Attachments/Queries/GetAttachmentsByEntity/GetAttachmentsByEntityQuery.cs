using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Attachment.Application.Attachments.Dtos;
using ERP.Modules.Attachment.Application.Attachments.Mapping;
using ERP.Modules.Attachment.Domain.Attachments;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Attachment.Application.Attachments.Queries.GetAttachmentsByEntity;

public sealed record GetAttachmentsByEntityQuery(string EntityType, Guid EntityId, int Page = 1, int PageSize = 20) : IQuery<PagedResult<AttachmentDto>>;

public sealed class GetAttachmentsByEntityQueryHandler(
    IAttachmentRepository attachmentRepository,
    ICurrentUserContext currentUser) : IRequestHandler<GetAttachmentsByEntityQuery, PagedResult<AttachmentDto>>
{
    public async Task<PagedResult<AttachmentDto>> Handle(GetAttachmentsByEntityQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.CompanyId
            ?? throw new DomainException("ATTACHMENT_COMPANY_REQUIRED", "The current user has no active company context.");

        var (items, totalCount) = await attachmentRepository.GetByEntityAsync(
            currentUser.TenantId, companyId, request.EntityType, request.EntityId, request.Page, request.PageSize, cancellationToken);

        return new PagedResult<AttachmentDto>(items.Select(a => a.ToDto()).ToList(), request.Page, request.PageSize, totalCount);
    }
}
