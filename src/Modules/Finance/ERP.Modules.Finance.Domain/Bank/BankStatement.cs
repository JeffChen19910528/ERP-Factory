using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ERP.Modules.Finance.Domain.Bank.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>
/// Aggregate Root. Company-owned, owns BankStatementLine children - header/owned-lines
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 7). An immutable, imported,
/// external document - Status is always Imported (terminal), a mis-imported statement is corrected by
/// importing a corrected file (a new, distinct ImportSourceHash), never by editing an existing one. Import is
/// idempotent by construction (Business Rule 8): a unique index on (CompanyId, BankAccountId,
/// ImportSourceHash) makes re-uploading byte-identical content a no-op re-fetch of the existing record - the
/// Application layer is responsible for catching the uniqueness violation and returning the existing
/// aggregate, this aggregate itself only ever computes/exposes the hash.
/// </summary>
public sealed class BankStatement : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<BankStatementLine> _lines = [];

    public Guid BankAccountId { get; private set; }

    public DateOnly StatementDate { get; private set; }

    public DateOnly PeriodStartDate { get; private set; }

    public DateOnly PeriodEndDate { get; private set; }

    public decimal OpeningBalance { get; private set; }

    public decimal ClosingBalance { get; private set; }

    public string ImportSourceHash { get; private set; } = null!;

    public string ImportedFileName { get; private set; } = null!;

    public BankStatementStatus Status { get; private set; }

    public IReadOnlyCollection<BankStatementLine> Lines => _lines.AsReadOnly();

    private BankStatement()
    {
    }

    private BankStatement(
        Guid id, Guid tenantId, Guid companyId, Guid bankAccountId, DateOnly statementDate, DateOnly periodStartDate,
        DateOnly periodEndDate, decimal openingBalance, decimal closingBalance, string importSourceHash, string importedFileName,
        Guid createdBy)
        : base(id, tenantId, companyId)
    {
        BankAccountId = bankAccountId;
        StatementDate = statementDate;
        PeriodStartDate = periodStartDate;
        PeriodEndDate = periodEndDate;
        OpeningBalance = openingBalance;
        ClosingBalance = closingBalance;
        ImportSourceHash = importSourceHash;
        ImportedFileName = importedFileName;
        Status = BankStatementStatus.Imported;
        MarkCreated(createdBy);
    }

    public static BankStatement Create(
        Guid tenantId, Guid companyId, Guid bankAccountId, DateOnly statementDate, DateOnly periodStartDate, DateOnly periodEndDate,
        decimal openingBalance, decimal closingBalance, string importSourceHash, string importedFileName, Guid createdBy)
    {
        if (bankAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_STATEMENT_ACCOUNT_REQUIRED", "A Bank Account is required.");
        }

        if (periodEndDate < periodStartDate)
        {
            throw new DomainException("BANK_STATEMENT_PERIOD_INVALID", "Period End Date cannot precede Period Start Date.");
        }

        if (string.IsNullOrWhiteSpace(importSourceHash))
        {
            throw new DomainException("BANK_STATEMENT_IMPORT_HASH_REQUIRED", "An Import Source Hash is required.");
        }

        if (string.IsNullOrWhiteSpace(importedFileName))
        {
            throw new DomainException("BANK_STATEMENT_FILE_NAME_REQUIRED", "An Imported File Name is required.");
        }

        var statement = new BankStatement(
            Guid.NewGuid(), tenantId, companyId, bankAccountId, statementDate, periodStartDate, periodEndDate, openingBalance,
            closingBalance, importSourceHash, importedFileName.Trim(), createdBy);

        statement.RaiseDomainEvent(new BankStatementImported(statement.Id, tenantId, companyId, bankAccountId));

        return statement;
    }

    /// <summary>SHA256(BankAccountId | PeriodStartDate | PeriodEndDate | raw file bytes) - the whole-import
    /// idempotency key (Business Rule 8). Deterministic and pure - covered by BankStatementTests.</summary>
    public static string ComputeImportSourceHash(Guid bankAccountId, DateOnly periodStartDate, DateOnly periodEndDate, byte[] fileBytes)
    {
        var prefix = string.Join(
            '|',
            bankAccountId.ToString(),
            periodStartDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            periodEndDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        var prefixBytes = Encoding.UTF8.GetBytes(prefix + '|');
        var buffer = new byte[prefixBytes.Length + fileBytes.Length];
        Buffer.BlockCopy(prefixBytes, 0, buffer, 0, prefixBytes.Length);
        Buffer.BlockCopy(fileBytes, 0, buffer, prefixBytes.Length, fileBytes.Length);

        return Convert.ToHexString(SHA256.HashData(buffer));
    }

    /// <summary>Appends one BankStatementLine, computing its own LineHash - the caller (Application layer)
    /// is responsible for checking LineHash uniqueness against every prior Statement for this Bank Account
    /// before calling this method (Business Rule 8); a within-file duplicate is simply never added by the
    /// caller skipping the call.</summary>
    public BankStatementLine AddLine(DateOnly lineDate, string description, decimal amount, string? externalReference)
    {
        var lineHash = BankStatementLine.ComputeLineHash(BankAccountId, lineDate, amount, externalReference, description);
        var line = new BankStatementLine(Id, BankAccountId, lineDate, description, amount, externalReference, lineHash);
        _lines.Add(line);
        return line;
    }

    /// <summary>Marks one owned Line Matched (Auto or Manual) once a BankReconciliationLine pairs it to a
    /// Bank Transaction - called by the Application layer immediately after the pairing succeeds, so a later
    /// Reconciliation's own Create never re-offers an already-matched Line as a candidate
    /// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 9).</summary>
    public void MarkLineMatched(Guid bankStatementLineId, Guid bankTransactionId)
    {
        var line = _lines.FirstOrDefault(l => l.Id == bankStatementLineId)
            ?? throw new EntityNotFoundException("BankStatementLine", bankStatementLineId);

        line.MarkMatched(bankTransactionId);
    }

    /// <summary>Marks one owned Line Adjusted once a Reconciliation Adjustment creates and links a new Bank
    /// Transaction to it (Business Rule 10).</summary>
    public void MarkLineAdjusted(Guid bankStatementLineId, Guid bankTransactionId)
    {
        var line = _lines.FirstOrDefault(l => l.Id == bankStatementLineId)
            ?? throw new EntityNotFoundException("BankStatementLine", bankStatementLineId);

        line.MarkAdjusted(bankTransactionId);
    }
}
