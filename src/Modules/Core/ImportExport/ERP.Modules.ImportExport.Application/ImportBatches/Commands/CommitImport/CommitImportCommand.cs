using System.Text.Json;
using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.ImportBatches.Dtos;
using ERP.Modules.ImportExport.Application.ImportBatches.Mapping;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Commands.CommitImport;

/// <summary>
/// Only callable after a successful Validate (an explicit, separate step - "only callable after a
/// successful/acknowledged preview" per the task brief). Persists every row the Validation Report marked
/// valid, one row at a time via the target provider's own CommitRowAsync - each row is the provider's own
/// aggregate/transaction, so a failure on row N is recorded as that row's own Failed outcome and does not
/// abort or corrupt rows already committed before it. The batch always transitions to Committed once
/// iteration completes (even with some row failures); "record exactly how many succeeded" rather than
/// treating a partial commit as a whole-batch failure.
/// </summary>
public sealed record CommitImportCommand(Guid ImportBatchId) : ICommand<ImportBatchDto>, IAuditableCommand
{
    public string ModuleName => "ImportExport";
    public string EntityName => "ImportBatch";
    public string Action => "Commit";
    public string? EntityId => ImportBatchId.ToString();
}

public sealed class CommitImportCommandValidator : AbstractValidator<CommitImportCommand>
{
    public CommitImportCommandValidator()
    {
        RuleFor(x => x.ImportBatchId).NotEmpty();
    }
}

public sealed class CommitImportCommandHandler(
    IImportBatchRepository importBatchRepository,
    IImportableEntityProviderRegistry providerRegistry,
    IImportExportFileStorage fileStorage,
    IFileParserRegistry fileParserRegistry,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CommitImportCommand, ImportBatchDto>
{
    public async Task<ImportBatchDto> Handle(CommitImportCommand request, CancellationToken cancellationToken)
    {
        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        if (batch.Status != ImportBatchStatus.Validated)
        {
            throw new BusinessRuleViolationException("IMPORT_BATCH_INVALID_TRANSITION", "Only a Validated import batch can be committed. Run ValidateImportCommand first.");
        }

        IImportableEntityProvider provider;
        try
        {
            provider = providerRegistry.Get(batch.EntityKey);
        }
        catch (InvalidOperationException ex)
        {
            batch.FailCommit(ex.Message);
            importBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new DomainException("IMPORT_ENTITY_KEY_NOT_REGISTERED", ex.Message);
        }

        var validationReport = JsonSerializer.Deserialize<ImportValidationReport>(batch.ValidationReportJson!)
            ?? throw new InvalidOperationException("Validation report could not be deserialized.");
        var validRowNumbers = validationReport.Rows.Where(r => r.IsValid).Select(r => r.RowNumber).ToHashSet();

        var storedFile = await fileStorage.ReadAsync(batch.FileReference, cancellationToken);
        var parser = fileParserRegistry.Get(batch.Format);
        ParsedImportFile parsed;
        using (var stream = new MemoryStream(storedFile.Content))
        {
            parsed = await parser.ParseAsync(stream, cancellationToken);
        }

        var outcomes = new List<(int RowNumber, ImportRowOperation Operation, string? EntityId, string? ErrorMessage)>();

        foreach (var row in parsed.Rows.Where(r => validRowNumbers.Contains(r.RowNumber)).OrderBy(r => r.RowNumber))
        {
            try
            {
                var result = await provider.CommitRowAsync(batch.TenantId, currentUser.UserId, row, cancellationToken);
                outcomes.Add((result.RowNumber, result.Operation, result.EntityId, result.ErrorMessage));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                outcomes.Add((row.RowNumber, ImportRowOperation.Failed, null, ex.Message));
            }
        }

        batch.Commit(outcomes, isAsync: false, DateTimeOffset.UtcNow);
        importBatchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return batch.ToDto();
    }
}
