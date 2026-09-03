using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Owned child entity of CustomerNote - same single-sided shape as CustomerInvoiceLine (docs/
/// specifications/usecases/finance/AccountsReceivable.md, Business Rule 7).</summary>
public sealed class CustomerNoteLine : Entity<Guid>
{
    public Guid CustomerNoteId { get; private set; }

    public Guid AccountId { get; private set; }

    public decimal Amount { get; private set; }

    public string? Description { get; private set; }

    private CustomerNoteLine()
    {
    }

    internal CustomerNoteLine(Guid customerNoteId, Guid accountId, decimal amount, string? description)
        : base(Guid.NewGuid())
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_NOTE_LINE_ACCOUNT_REQUIRED", "An Account is required on every Customer Note Line.");
        }

        if (amount <= 0)
        {
            throw new DomainException("CUSTOMER_NOTE_LINE_AMOUNT_INVALID", "Amount must be positive on every Customer Note Line.");
        }

        CustomerNoteId = customerNoteId;
        AccountId = accountId;
        Amount = amount;
        Description = description?.Trim();
    }
}
