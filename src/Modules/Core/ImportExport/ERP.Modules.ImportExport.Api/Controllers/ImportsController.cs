using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.ImportExport.Api.Contracts;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.CommitImport;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.RollbackImportBatch;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.UploadImportFile;
using ERP.Modules.ImportExport.Application.ImportBatches.Commands.ValidateImport;
using ERP.Modules.ImportExport.Application.ImportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetErrorReport;
using ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetImportBatchById;
using ERP.Modules.ImportExport.Application.ImportBatches.Queries.GetValidationReport;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.ImportExport.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.ImportExport.Api.Controllers;

/// <summary>Upload -> Validate/Preview -> Commit -> (optional) Rollback, the full Import pipeline. Every action requires an explicit ImportExport.Import.* permission policy.</summary>
[Route("api/v1/core/imports")]
public sealed class ImportsController(ISender sender) : ApiControllerBase
{
    [HttpPost]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportUpload)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload([FromForm] UploadImportFileRequest request, CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream();
        await request.File.CopyToAsync(stream, cancellationToken);

        var batchId = await sender.Send(
            new UploadImportFileCommand(request.EntityKey, request.File.FileName, request.Format, stream.ToArray()),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = batchId }, ApiResponse<Guid>.Ok(batchId));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportRead)]
    [ProducesResponseType(typeof(ApiResponse<ImportBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetImportBatchByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("{id:guid}/validate")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportValidate)]
    [ProducesResponseType(typeof(ApiResponse<ImportValidationReport>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Validate(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ValidateImportCommand(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/validation-report")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportRead)]
    [ProducesResponseType(typeof(ApiResponse<ImportValidationReport>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetValidationReport(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetValidationReportQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/error-report")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetErrorReport(Guid id, [FromQuery] ReportOutputFormat format, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new GetErrorReportQuery(id, format), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost("{id:guid}/commit")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportCommit)]
    [ProducesResponseType(typeof(ApiResponse<ImportBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Commit(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CommitImportCommand(id), cancellationToken);
        return Success(result);
    }

    [HttpPost("{id:guid}/rollback")]
    [Authorize(Policy = ImportExportPermissions.ImportExportImportRollback)]
    [ProducesResponseType(typeof(ApiResponse<ImportBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Rollback(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RollbackImportBatchCommand(id), cancellationToken);
        return Success(result);
    }
}
