using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.ExportBatches.Services;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.Modules.Reporting.Application.Export;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Commands.RunExport;

/// <summary>Synchronous run for small/interactive exports - creates the ExportBatch, runs it to completion in the same request, returns the exported bytes directly, never notifies (mirrors Reporting Engine's RunReportCommand).</summary>
public sealed record RunExportCommand(string EntityKey, IReadOnlyDictionary<string, string> Parameters, ExportFileFormat Format) : ICommand<ReportResultFile>;

public sealed class RunExportCommandValidator : AbstractValidator<RunExportCommand>
{
    public RunExportCommandValidator()
    {
        RuleFor(x => x.EntityKey).NotEmpty();
        RuleFor(x => x.Format).IsInEnum();
    }
}

public sealed class RunExportCommandHandler(
    IExportBatchRepository exportBatchRepository,
    IExportBatchRunner runner,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RunExportCommand, ReportResultFile>
{
    public async Task<ReportResultFile> Handle(RunExportCommand request, CancellationToken cancellationToken)
    {
        var batch = ExportBatch.Request(
            currentUser.TenantId, request.EntityKey, currentUser.UserId, currentUser.UserName,
            request.Parameters, request.Format, isAsync: false, notificationRecipient: null, DateTimeOffset.UtcNow);

        exportBatchRepository.Add(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var bytes = await runner.RunAsync(batch.Id, cancellationToken);

        var extension = request.Format == ExportFileFormat.Excel ? "xlsx" : "csv";
        var contentType = request.Format == ExportFileFormat.Excel
            ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            : "text/csv";

        return new ReportResultFile(bytes, contentType, $"{request.EntityKey}-{batch.Id:N}.{extension}");
    }
}
