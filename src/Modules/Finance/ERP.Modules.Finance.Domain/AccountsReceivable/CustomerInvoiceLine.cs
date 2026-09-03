using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>
/// Owned child entity of CustomerInvoice - unlike JournalEntryLine/VoucherLine, a Line carries no separate
/// Debit/Credit split: every Line is implicitly the Credit (Revenue) side, with the Invoice's own single
/// ReceivableAccountId always the Debit side (docs/specifications/usecases/finance/AccountsReceivable.md,
/// Business Rule 2) - the structural mirror image of SupplierInvoiceLine. AccountId/Amount are immutable
/// after Create. Account existence/IsPostingAllowed/Active validation is the Application layer's own
/// responsibility.
/// </summary>
public sealed class CustomerInvoiceLine : Entity<Guid>
{
    public Guid CustomerInvoiceId { get; private set; }

    public Guid AccountId { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Optional reference into Tax master data only (never duplicated here) - when set, Tax Posting
    /// treats this Line's own <see cref="Amount"/> as the Output Tax taxable base once the Invoice is Approved
    /// (docs/specifications/usecases/finance/TaxPosting.md). Additive field: a Line with no Tax Profile behaves
    /// exactly as before this feature existed.</summary>
    public Guid? TaxProfileId { get; private set; }

    private CustomerInvoiceLine()
    {
    }

    internal CustomerInvoiceLine(Guid customerInvoiceId, Guid accountId, decimal amount, string? description, Guid? taxProfileId = null)
        : base(Guid.NewGuid())
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_INVOICE_LINE_ACCOUNT_REQUIRED", "An Account is required on every Customer Invoice Line.");
        }

        if (amount <= 0)
        {
            throw new DomainException("CUSTOMER_INVOICE_LINE_AMOUNT_INVALID", "Amount must be positive on every Customer Invoice Line.");
        }

        CustomerInvoiceId = customerInvoiceId;
        AccountId = accountId;
        Amount = amount;
        Description = description?.Trim();
        TaxProfileId = taxProfileId;
    }
}
