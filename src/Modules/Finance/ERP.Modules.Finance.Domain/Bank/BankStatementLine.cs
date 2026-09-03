using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Owned child entity of BankStatement - one immutable line per row of an imported bank statement
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 7). Amount is signed (positive is
/// money in, negative is money out), exactly as printed on a real statement, unlike BankTransaction.Amount
/// which is always positive. LineHash is the dedupe key (Business Rule 8) - computed once at Create time and
/// never recomputed.</summary>
public sealed class BankStatementLine : Entity<Guid>
{
    public Guid BankStatementId { get; private set; }

    /// <summary>Denormalized from the owning BankStatement's own BankAccountId, set once at Create time -
    /// exists purely to support the (BankAccountId, LineHash) unique index (Database Candidates) since the
    /// dedupe key must be enforceable per Bank Account across every prior Statement, not just this one.</summary>
    public Guid BankAccountId { get; private set; }

    public DateOnly LineDate { get; private set; }

    public string Description { get; private set; } = null!;

    public decimal Amount { get; private set; }

    public string? ExternalReference { get; private set; }

    public string LineHash { get; private set; } = null!;

    public Guid? MatchedBankTransactionId { get; private set; }

    public BankStatementLineMatchStatus MatchStatus { get; private set; }

    private BankStatementLine()
    {
    }

    internal BankStatementLine(
        Guid bankStatementId, Guid bankAccountId, DateOnly lineDate, string description, decimal amount, string? externalReference,
        string lineHash)
        : base(Guid.NewGuid())
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("BANK_STATEMENT_LINE_DESCRIPTION_REQUIRED", "A Description is required on every Statement Line.");
        }

        if (amount == 0)
        {
            throw new DomainException("BANK_STATEMENT_LINE_AMOUNT_INVALID", "A Statement Line Amount cannot be zero.");
        }

        BankStatementId = bankStatementId;
        BankAccountId = bankAccountId;
        LineDate = lineDate;
        Description = description;
        Amount = amount;
        ExternalReference = string.IsNullOrWhiteSpace(externalReference) ? null : externalReference.Trim();
        LineHash = lineHash;
        MatchStatus = BankStatementLineMatchStatus.Unmatched;
    }

    /// <summary>SHA256(BankAccountId | LineDate | Amount | ExternalReference | Description) - the dedupe key
    /// deduplicated against every LineHash already recorded for a Bank Account, across all prior Statements
    /// (Business Rule 8). Deterministic and pure - covered by BankStatementTests.</summary>
    public static string ComputeLineHash(Guid bankAccountId, DateOnly lineDate, decimal amount, string? externalReference, string description)
    {
        var raw = string.Join(
            '|',
            bankAccountId.ToString(),
            lineDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            amount.ToString("0.0000", CultureInfo.InvariantCulture),
            (externalReference ?? string.Empty).Trim(),
            description.Trim());

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }

    internal void MarkMatched(Guid bankTransactionId)
    {
        MatchedBankTransactionId = bankTransactionId;
        MatchStatus = BankStatementLineMatchStatus.Matched;
    }

    internal void MarkAdjusted(Guid bankTransactionId)
    {
        MatchedBankTransactionId = bankTransactionId;
        MatchStatus = BankStatementLineMatchStatus.Adjusted;
    }
}
