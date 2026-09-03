using System.Globalization;
using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankStatementAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatement;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.ImportBankStatement;

/// <summary>Imports a CSV Bank Statement - idempotent by construction (docs/specifications/usecases/finance/
/// BankManagement.md, Business Rule 8): a byte-identical re-upload for the same Bank Account/Period is
/// mapped to "return existing", never a hard error; within one import, a Line whose own LineHash already
/// exists for this Bank Account (in this or any prior Statement) is silently skipped and counted, never
/// double-imported. CSV columns: Date, Description, Amount, Reference (fixed layout, this sprint's only
/// import format - Constraints).</summary>
public sealed record ImportBankStatementCommand(
    Guid BankAccountId, DateOnly StatementDate, DateOnly PeriodStartDate, DateOnly PeriodEndDate, decimal OpeningBalance,
    decimal ClosingBalance, string FileName, byte[] FileContent) : ICommand<ImportBankStatementResultDto>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankStatement";
    public string Action => "Import";
    public string? EntityId => null;
}

public sealed class ImportBankStatementCommandValidator : AbstractValidator<ImportBankStatementCommand>
{
    public ImportBankStatementCommandValidator()
    {
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.PeriodEndDate).GreaterThanOrEqualTo(x => x.PeriodStartDate);
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.FileContent).NotEmpty();
    }
}

public sealed class ImportBankStatementCommandHandler(
    IBankStatementRepository bankStatementRepository, IBankAccountRepository bankAccountRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ImportBankStatementCommand, ImportBankStatementResultDto>
{
    public async Task<ImportBankStatementResultDto> Handle(ImportBankStatementCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to import a Bank Statement.");

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);
        bankAccount.EnsureBelongsToCompany(companyId);

        var importSourceHash = BankStatementAggregate.ComputeImportSourceHash(
            request.BankAccountId, request.PeriodStartDate, request.PeriodEndDate, request.FileContent);

        var existing = await bankStatementRepository.GetByImportSourceHashAsync(companyId, request.BankAccountId, importSourceHash, cancellationToken);
        if (existing is not null)
        {
            return new ImportBankStatementResultDto(existing.Id, WasAlreadyImported: true, LinesImported: 0, LinesSkippedAsDuplicate: 0);
        }

        var rows = ParseCsv(request.FileContent);

        var statement = BankStatementAggregate.Create(
            currentUser.TenantId, companyId, request.BankAccountId, request.StatementDate, request.PeriodStartDate, request.PeriodEndDate,
            request.OpeningBalance, request.ClosingBalance, importSourceHash, request.FileName, currentUser.UserId);

        var seenHashesInThisImport = new HashSet<string>(StringComparer.Ordinal);
        var linesImported = 0;
        var linesSkipped = 0;

        foreach (var row in rows)
        {
            var lineHash = global::ERP.Modules.Finance.Domain.Bank.BankStatementLine.ComputeLineHash(
                request.BankAccountId, row.LineDate, row.Amount, row.Reference, row.Description);

            if (!seenHashesInThisImport.Add(lineHash))
            {
                linesSkipped++;
                continue;
            }

            if (await bankStatementRepository.ExistsWithLineHashAsync(companyId, request.BankAccountId, lineHash, cancellationToken))
            {
                linesSkipped++;
                continue;
            }

            statement.AddLine(row.LineDate, row.Description, row.Amount, row.Reference);
            linesImported++;
        }

        bankStatementRepository.Add(statement);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception)
        {
            // Concurrency guard: two simultaneous imports of the same file race on the (CompanyId,
            // BankAccountId, ImportSourceHash) unique index. The loser's own insert is caught here and
            // mapped to "return existing", never a 500 (Business Rule 8, Integration Test: Concurrency).
            var raceWinner = await bankStatementRepository.GetByImportSourceHashAsync(companyId, request.BankAccountId, importSourceHash, cancellationToken);
            if (raceWinner is not null)
            {
                return new ImportBankStatementResultDto(raceWinner.Id, WasAlreadyImported: true, LinesImported: 0, LinesSkippedAsDuplicate: 0);
            }

            throw;
        }

        return new ImportBankStatementResultDto(statement.Id, WasAlreadyImported: false, linesImported, linesSkipped);
    }

    private static List<CsvRow> ParseCsv(byte[] fileContent)
    {
        var text = System.Text.Encoding.UTF8.GetString(fileContent);
        var lines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

        var rows = new List<CsvRow>();
        var startIndex = 0;

        if (lines.Length > 0 && lines[0].TrimStart().StartsWith("Date", StringComparison.OrdinalIgnoreCase))
        {
            startIndex = 1;
        }

        for (var i = startIndex; i < lines.Length; i++)
        {
            var columns = lines[i].Split(',');
            if (columns.Length < 3)
            {
                continue;
            }

            var lineDate = DateOnly.Parse(columns[0].Trim(), CultureInfo.InvariantCulture);
            var description = columns[1].Trim();
            var amount = decimal.Parse(columns[2].Trim(), CultureInfo.InvariantCulture);
            var reference = columns.Length > 3 ? columns[3].Trim() : null;

            rows.Add(new CsvRow(lineDate, description, amount, string.IsNullOrWhiteSpace(reference) ? null : reference));
        }

        return rows;
    }

    private sealed record CsvRow(DateOnly LineDate, string Description, decimal Amount, string? Reference);
}
