using ERP.BuildingBlocks.Api.Responses;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Attachment.Api.Contracts;
using ERP.Modules.Attachment.Application.Attachments.Commands.DeleteAttachment;
using ERP.Modules.Attachment.Application.Attachments.Commands.UploadAttachment;
using ERP.Modules.Attachment.Application.Attachments.Commands.UploadNewVersion;
using ERP.Modules.Attachment.Application.Attachments.Dtos;
using ERP.Modules.Attachment.Application.Attachments.Queries.DownloadAttachment;
using ERP.Modules.Attachment.Application.Attachments.Queries.GetAttachmentsByEntity;
using ERP.Modules.Attachment.Application.Attachments.Queries.GetAttachmentVersions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Attachment.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Attachment.Api.Controllers;

/// <summary>
/// Generic, platform-wide file attachment endpoint. Any module associates files with one of its own
/// aggregates by passing a stable EntityType string (e.g. "Purchase.Rfq", "Sales.SalesOrder",
/// "MasterData.Customer", "MasterData.Supplier") plus that aggregate's own id - this module never
/// references the consuming module. Every action requires an explicit Attachment.File.* permission policy.
/// </summary>
[Route("api/v1/core/attachments")]
public sealed class AttachmentsController(ISender sender) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileUpload)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload([FromForm] UploadAttachmentRequest request, CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await request.File.CopyToAsync(stream, cancellationToken);

        var attachmentId = await sender.Send(
            new UploadAttachmentCommand(request.EntityType, request.EntityId, request.File.FileName, request.File.ContentType, stream.ToArray(), request.Description),
            cancellationToken);

        return CreatedAtAction(nameof(GetVersions), new { id = attachmentId }, ApiResponse<Guid>.Ok(attachmentId));
    }

    [HttpPost("{id:guid}/versions")]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileUpload)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status201Created)]
    public async Task<IActionResult> UploadVersion(Guid id, [FromForm] UploadAttachmentVersionRequest request, CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await request.File.CopyToAsync(stream, cancellationToken);

        var versionNumber = await sender.Send(
            new UploadNewVersionCommand(id, request.File.FileName, request.File.ContentType, stream.ToArray()),
            cancellationToken);

        return Success(versionNumber);
    }

    [HttpGet("{id:guid}/download")]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileDownload)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid id, [FromQuery] int? version, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new DownloadAttachmentQuery(id, version), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileRead)]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<AttachmentDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByEntity([FromQuery] string entityType, [FromQuery] Guid entityId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAttachmentsByEntityQuery(entityType, entityId, page, pageSize), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/versions")]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileRead)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttachmentVersionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVersions(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetAttachmentVersionsQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AttachmentPermissions.AttachmentFileDelete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteAttachmentCommand(id), cancellationToken);
        return NoContent();
    }
}
