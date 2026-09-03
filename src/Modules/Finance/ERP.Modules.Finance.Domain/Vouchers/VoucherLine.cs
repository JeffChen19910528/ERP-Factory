using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Vouchers;

/// <summary>
/// Owned child entity of Voucher - field-for-field identical shape to JournalEntryLine, since a Voucher's
/// own Lines become a JournalEntry's own Lines unchanged at Post time (docs/specifications/usecases/finance/
/// Voucher.md, Business Rule 2). Exactly one of DebitAmount/CreditAmount is positive, never both, never
/// neither (VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT). AccountId is immutable after Create - correcting it is
/// Reverse-and-recreate, never edit-in-place. Account existence/IsPostingAllowed/Active validation is the
/// Application layer's own responsibility.
/// </summary>
public sealed class VoucherLine : Entity<Guid>
{
    public Guid VoucherId { get; private set; }

    public Guid AccountId { get; private set; }

    public decimal DebitAmount { get; private set; }

    public decimal CreditAmount { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public string? Description { get; private set; }

    private VoucherLine()
    {
    }

    internal VoucherLine(Guid voucherId, Guid accountId, decimal debitAmount, decimal creditAmount, Guid? currencyId, string? description)
        : base(Guid.NewGuid())
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("VOUCHER_LINE_ACCOUNT_REQUIRED", "An Account is required on every Voucher Line.");
        }

        var isDebit = debitAmount > 0;
        var isCredit = creditAmount > 0;

        if (isDebit == isCredit)
        {
            throw new BusinessRuleViolationException(
                "VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT", "Exactly one of Debit Amount or Credit Amount must be positive on a Voucher Line.");
        }

        if (debitAmount < 0 || creditAmount < 0)
        {
            throw new DomainException("VOUCHER_LINE_AMOUNT_INVALID", "Debit Amount and Credit Amount cannot be negative.");
        }

        VoucherId = voucherId;
        AccountId = accountId;
        DebitAmount = debitAmount;
        CreditAmount = creditAmount;
        CurrencyId = currencyId;
        Description = description?.Trim();
    }

    /// <summary>Used only by Voucher.CreateReversal to build the new reversing Voucher's own Lines - swaps
    /// Debit/Credit exactly (Business Rule 7).</summary>
    internal VoucherLine ToSwapped(Guid newVoucherId) =>
        new(newVoucherId, AccountId, CreditAmount, DebitAmount, CurrencyId, Description);
}
