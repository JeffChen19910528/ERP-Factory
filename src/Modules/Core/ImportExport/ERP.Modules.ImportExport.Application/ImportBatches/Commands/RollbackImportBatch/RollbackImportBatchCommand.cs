using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.ImportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ImportBatches.Mapping;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Commands.RollbackImportBatch;

/// <summary>
/// Reverses every row this batch's Commit recorded as Created, by calling the target provider's
/// RollbackCreatedAsync once per row - each reversal is its own transaction, so one row's reversal failing
/// does not block the others; any row whose reversal call itself throws is recorded via
/// ImportBatch.MarkRowRollbackFailed and left un-reversed. Rows recorded as Updated are NEVER touched by
/// this command - see ImportBatch.RollBack's doc comment and the module README's "rollback scope" section
/// for exactly why (no before-update snapshot exists in this pass to restore).
/// </summary>
public sealed record RollbackImportBatchCommand(Guid ImportBatchId) : ICommand<ImportBatchDto>, IAuditableCommand
{
    public string ModuleName => "ImportExport";
    public string EntityName => "ImportBatch";
    public string Action => "Rollback";
    public string? EntityId => ImportBatchId.ToString();
}

public sealed class RollbackImportBatchCommandValidator : AbstractValidator<RollbackImportBatchCommand>
{
    public RollbackImportBatchCommandValidator()
    {
        RuleFor(x => x.ImportBatchId).NotEmpty();
    }
}

public sealed class RollbackImportBatchCommandHandler(
    IImportBatchRepository importBatchRepository,
    IImportableEntityProviderRegistry providerRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RollbackImportBatchCommand, ImportBatchDto>
{
    public async Task<ImportBatchDto> Handle(RollbackImportBatchCommand request, CancellationToken cancellationToken)
    {
        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        if (batch.Status != ImportBatchStatus.Committed)
        {
            throw new BusinessRuleViolationException("IMPORT_BATCH_INVALID_TRANSITION", "Only a Committed import batch can be rolled back.");
        }

        var provider = providerRegistry.Get(batch.EntityKey);
        var reversibleRows = batch.GetReversibleRows();

        var reversed = new List<int>();
        foreach (var row in reversibleRows)
        {
            try
            {
                await provider.RollbackCreatedAsync(batch.TenantId, currentUser.UserId, row.EntityId!, cancellationToken);
                reversed.Add(row.RowNumber);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                batch.MarkRowRollbackFailed(row.RowNumber, ex.Message);
            }
        }

        batch.RollBack(reversed, DateTimeOffset.UtcNow);
        importBatchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return batch.ToDto();
    }
}
