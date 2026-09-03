using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Owned child entity of SupplierNote - same single-sided shape as SupplierInvoiceLine (docs/
/// specifications/usecases/finance/AccountsPayable.md, Business Rule 7).</summary>
public sealed class SupplierNoteLine : Entity<Guid>
{
    public Guid SupplierNoteId { get; private set; }

    public Guid AccountId { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    private SupplierNoteLine()
    {
    }

    internal SupplierNoteLine(Guid supplierNoteId, Guid accountId, decimal amount, string? description)
        : base(Guid.NewGuid())
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_NOTE_LINE_ACCOUNT_REQUIRED", "An Account is required on every Supplier Note Line.");
        }

        if (amount <= 0)
        {
            throw new DomainException("SUPPLIER_NOTE_LINE_AMOUNT_INVALID", "Amount must be positive on every Supplier Note Line.");
        }

        SupplierNoteId = supplierNoteId;
        AccountId = accountId;
        Amount = amount;
        Description = description?.Trim();
    }
}
