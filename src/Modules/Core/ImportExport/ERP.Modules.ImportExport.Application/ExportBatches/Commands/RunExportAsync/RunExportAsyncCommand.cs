using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.ExportBatches.Jobs;
using ERP.Modules.ImportExport.Domain.ExportBatches;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using Hangfire;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ExportBatches.Commands.RunExportAsync;

/// <summary>
/// Queues a large export via the scheduler already wired into ERP.WebHost/Program.cs (Hangfire), matching
/// Reporting Engine's RunReportAsyncCommand pattern exactly - creates a Pending ExportBatch, enqueues the
/// background job, returns immediately with the batch id for polling, and notifies the requester on
/// completion/failure since this run is not interactive.
/// </summary>
public sealed record RunExportAsyncCommand(string EntityKey, IReadOnlyDictionary<string, string> Parameters, ExportFileFormat Format) : ICommand<Guid>;

public sealed class RunExportAsyncCommandValidator : AbstractValidator<RunExportAsyncCommand>
{
    public RunExportAsyncCommandValidator()
    {
        RuleFor(x => x.EntityKey).NotEmpty();
        RuleFor(x => x.Format).IsInEnum();
    }
}

public sealed class RunExportAsyncCommandHandler(
    IExportBatchRepository exportBatchRepository,
    IBackgroundJobClient backgroundJobClient,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RunExportAsyncCommand, Guid>
{
    public async Task<Guid> Handle(RunExportAsyncCommand request, CancellationToken cancellationToken)
    {
        var batch = ExportBatch.Request(
            currentUser.TenantId, request.EntityKey, currentUser.UserId, currentUser.UserName,
            request.Parameters, request.Format, isAsync: true, notificationRecipient: currentUser.UserName, DateTimeOffset.UtcNow);

        exportBatchRepository.Add(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        backgroundJobClient.Enqueue<IExportBatchJob>(job => job.RunAsync(batch.Id, CancellationToken.None));

        return batch.Id;
    }
}
