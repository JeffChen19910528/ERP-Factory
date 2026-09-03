using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.ImportExport.Api.Contracts;
using ERP.Modules.ImportExport.Application.ExportBatches.Commands.RunExport;
using ERP.Modules.ImportExport.Application.ExportBatches.Commands.RunExportAsync;
using ERP.Modules.ImportExport.Application.ExportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ExportBatches.Queries.GetExportBatchById;
using ERP.Modules.ImportExport.Application.ExportBatches.Queries.GetExportResult;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.ImportExport.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.ImportExport.Api.Controllers;

/// <summary>Runs a bulk export for any registered IReportDataProvider EntityKey (Csv/Excel only - see ExportFileFormat's doc comment for why Pdf is excluded). Every action requires an explicit ImportExport.Export.* permission policy.</summary>
[Route("api/v1/core/exports")]
public sealed class ExportsController(ISender sender) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = ImportExportPermissions.ImportExportExportRead)]
    [ProducesResponseType(typeof(ApiResponse<ExportBatchDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetExportBatchByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpGet("{id:guid}/download")]
    [Authorize(Policy = ImportExportPermissions.ImportExportExportRead)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await sender.Send(new GetExportResultQuery(id), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Synchronous run for small/interactive exports - returns the exported bytes directly.</summary>
    [HttpPost("run")]
    [Authorize(Policy = ImportExportPermissions.ImportExportExportRun)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Run(RunExportRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RunExportCommand(request.EntityKey, request.Parameters, request.Format), cancellationToken);
        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>Queues the export via the existing Hangfire scheduler for large datasets and returns immediately with the batch id for polling.</summary>
    [HttpPost("run-async")]
    [Authorize(Policy = ImportExportPermissions.ImportExportExportRun)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status202Accepted)]
    public async Task<IActionResult> RunAsync(RunExportRequest request, CancellationToken cancellationToken)
    {
        var batchId = await sender.Send(new RunExportAsyncCommand(request.EntityKey, request.Parameters, request.Format), cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = batchId }, ApiResponse<Guid>.Ok(batchId));
    }
}
