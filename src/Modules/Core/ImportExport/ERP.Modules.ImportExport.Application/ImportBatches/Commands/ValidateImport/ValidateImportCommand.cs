using System.Text.Json;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Application.Storage;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.ImportExport.Application.ImportBatches.Commands.ValidateImport;

/// <summary>
/// The "Validation Report"/"Preview" step: parses the stored file, rejects it outright if its header row
/// does not match the target provider's declared required columns (a malformed/wrong-schema file never
/// reaches per-row business validation), then runs both duplicate-detection passes (within-file, computed
/// here from the provider's declared NaturalKeyColumns; against-existing-data, delegated to the provider's
/// own ExistsAsync) and the provider's own field-level ValidateAsync. Nothing is persisted to the target
/// entity by this step - only the ImportBatch's own validation summary.
/// </summary>
public sealed record ValidateImportCommand(Guid ImportBatchId) : ICommand<ImportValidationReport>;

public sealed class ValidateImportCommandValidator : AbstractValidator<ValidateImportCommand>
{
    public ValidateImportCommandValidator()
    {
        RuleFor(x => x.ImportBatchId).NotEmpty();
    }
}

public sealed class ValidateImportCommandHandler(
    IImportBatchRepository importBatchRepository,
    IImportableEntityProviderRegistry providerRegistry,
    IImportExportFileStorage fileStorage,
    IFileParserRegistry fileParserRegistry,
    IUnitOfWork unitOfWork) : IRequestHandler<ValidateImportCommand, ImportValidationReport>
{
    public async Task<ImportValidationReport> Handle(ValidateImportCommand request, CancellationToken cancellationToken)
    {
        var batch = await importBatchRepository.GetByIdAsync(request.ImportBatchId, cancellationToken)
            ?? throw new EntityNotFoundException("ImportBatch", request.ImportBatchId);

        if (batch.Status != ImportBatchStatus.Uploaded)
        {
            throw new BusinessRuleViolationException("IMPORT_BATCH_INVALID_TRANSITION", "Only an Uploaded import batch can be validated.");
        }

        var provider = providerRegistry.Get(batch.EntityKey);
        var storedFile = await fileStorage.ReadAsync(batch.FileReference, cancellationToken);
        var parser = fileParserRegistry.Get(batch.Format);

        ParsedImportFile parsed;
        try
        {
            using var stream = new MemoryStream(storedFile.Content);
            parsed = await parser.ParseAsync(stream, cancellationToken);
        }
        catch (FileParseException ex)
        {
            batch.FailValidation($"The uploaded file could not be parsed: {ex.Message}");
            importBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new DomainException("IMPORT_FILE_MALFORMED", $"The uploaded file could not be parsed: {ex.Message}");
        }

        var missingRequiredColumns = provider.Columns
            .Where(c => c.Required)
            .Select(c => c.Name)
            .Where(name => !parsed.Headers.Contains(name, StringComparer.OrdinalIgnoreCase))
            .ToList();

        if (missingRequiredColumns.Count > 0)
        {
            var message = $"The uploaded file is missing required column(s): {string.Join(", ", missingRequiredColumns)}.";
            batch.FailValidation(message);
            importBatchRepository.Update(batch);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new DomainException("IMPORT_FILE_SCHEMA_MISMATCH", message);
        }

        var withinFileDuplicateRowNumbers = DetectWithinFileDuplicates(parsed.Rows, provider.NaturalKeyColumns);
        var fieldValidation = await provider.ValidateAsync(batch.TenantId, parsed.Rows, cancellationToken);

        var rows = fieldValidation
            .Select(r => new ImportRowValidationResult(r.RowNumber, r.FieldErrors, withinFileDuplicateRowNumbers.Contains(r.RowNumber), r.IsDuplicateWithExisting))
            .OrderBy(r => r.RowNumber)
            .ToList();

        var validCount = rows.Count(r => r.IsValid);
        var report = new ImportValidationReport(parsed.Rows.Count, validCount, parsed.Rows.Count - validCount, rows);

        batch.MarkValidated(report.TotalRowCount, report.ValidRowCount, report.InvalidRowCount, JsonSerializer.Serialize(report), DateTimeOffset.UtcNow);
        importBatchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return report;
    }

    private static HashSet<int> DetectWithinFileDuplicates(IReadOnlyList<ImportRowData> rows, IReadOnlyList<string> naturalKeyColumns)
    {
        var duplicateRowNumbers = new HashSet<int>();
        if (naturalKeyColumns.Count == 0)
        {
            return duplicateRowNumbers;
        }

        var seen = new Dictionary<string, int>();
        foreach (var row in rows)
        {
            var key = string.Join('', naturalKeyColumns.Select(c => row.Get(c)?.Trim().ToUpperInvariant()));
            if (seen.ContainsKey(key))
            {
                duplicateRowNumbers.Add(row.RowNumber);
            }
            else
            {
                seen[key] = row.RowNumber;
            }
        }

        return duplicateRowNumbers;
    }
}
