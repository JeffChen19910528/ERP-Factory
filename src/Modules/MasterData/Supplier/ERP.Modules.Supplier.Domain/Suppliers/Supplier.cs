using ERP.Modules.Supplier.Domain.Suppliers.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Supplier.Domain.Suppliers;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture exactly (see
/// Customer/README.md). Where Customer extends credit TO the business, Supplier is the AP side -
/// PaymentTermDays and SupplierRating replace CreditLimit/CreditRating; there is no equivalent of
/// "PreferredWarehouseId" (receiving-warehouse choice belongs to Purchase, not master data).
/// </summary>
public sealed class Supplier : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SupplierAddress> _addresses = [];
    private readonly List<SupplierContact> _contacts = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? ShortName { get; private set; }

    public SupplierType Type { get; private set; }

    public SupplierCategory Category { get; private set; }

    public string? TaxNumber { get; private set; }

    public string? BusinessNumber { get; private set; }

    public SupplierStatus Status { get; private set; }

    public int PaymentTermDays { get; private set; }

    public SupplierRating Rating { get; private set; }

    public string? BlockedReason { get; private set; }

    public Guid? PreferredCurrencyId { get; private set; }

    public Guid? PreferredTaxProfileId { get; private set; }

    public IReadOnlyCollection<SupplierAddress> Addresses => _addresses.AsReadOnly();

    public IReadOnlyCollection<SupplierContact> Contacts => _contacts.AsReadOnly();

    private Supplier()
    {
    }

    private Supplier(
        Guid id, Guid tenantId, Guid companyId, string code, string name, SupplierType type, SupplierCategory category, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        Category = category;
        Status = SupplierStatus.Draft;
        PaymentTermDays = 0;
        Rating = SupplierRating.Unrated;
        MarkCreated(createdBy);
    }

    public static Supplier Create(
        Guid tenantId, Guid companyId, string code, string name, SupplierType type, SupplierCategory category, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SUPPLIER_CODE_REQUIRED", "Supplier code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("SUPPLIER_NAME_REQUIRED", "Supplier name is required.");
        }

        var supplier = new Supplier(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, category, createdBy);
        supplier.RaiseDomainEvent(new SupplierCreated(supplier.Id, supplier.TenantId, supplier.CompanyId, supplier.Code, supplier.Name));
        return supplier;
    }

    public void Update(string name, string? shortName, string? taxNumber, string? businessNumber, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("SUPPLIER_NAME_REQUIRED", "Supplier name is required.");
        }

        Name = name.Trim();
        ShortName = shortName?.Trim();
        TaxNumber = taxNumber?.Trim();
        BusinessNumber = businessNumber?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierUpdated(Id));
    }

    public void SetPreferences(Guid? currencyId, Guid? taxProfileId, Guid actorId)
    {
        PreferredCurrencyId = currencyId;
        PreferredTaxProfileId = taxProfileId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (SupplierStatus.Draft or SupplierStatus.Inactive))
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVALID_TRANSITION", "Only a Draft or Inactive supplier can become Active.");
        }

        Status = SupplierStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierActivated(Id));
    }

    public void Block(string reason, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SUPPLIER_BLOCK_REASON_REQUIRED", "A reason is required to block a supplier.");
        }

        if (Status != SupplierStatus.Active)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVALID_TRANSITION", "Only an Active supplier can be blocked.");
        }

        Status = SupplierStatus.Blocked;
        BlockedReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierBlocked(Id, BlockedReason));
    }

    public void Unblock(Guid actorId)
    {
        if (Status != SupplierStatus.Blocked)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVALID_TRANSITION", "Only a Blocked supplier can be unblocked.");
        }

        Status = SupplierStatus.Active;
        BlockedReason = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierUnblocked(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != SupplierStatus.Active)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVALID_TRANSITION", "Only an Active supplier can become Inactive.");
        }

        Status = SupplierStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != SupplierStatus.Inactive)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVALID_TRANSITION", "Only an Inactive supplier can be archived.");
        }

        Status = SupplierStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new SupplierArchived(Id));
    }

    public bool CanTransact() => Status == SupplierStatus.Active;

    public void ChangePaymentTerm(int paymentTermDays, Guid actorId)
    {
        if (paymentTermDays < 0)
        {
            throw new DomainException("SUPPLIER_PAYMENT_TERM_INVALID", "Payment term days cannot be negative.");
        }

        PaymentTermDays = paymentTermDays;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierPaymentTermChanged(Id, paymentTermDays));
    }

    public void ChangeRating(SupplierRating newRating, Guid actorId)
    {
        Rating = newRating;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierRatingChanged(Id, newRating));
    }

    public void AddAddress(
        SupplierAddressType type, string line1, string? line2, string city, string? state, string postalCode, string countryCode,
        bool isPrimary, Guid actorId)
    {
        if (isPrimary)
        {
            foreach (var existing in _addresses.Where(a => a.Type == type))
            {
                existing.ClearPrimary();
            }
        }

        _addresses.Add(new SupplierAddress(Id, type, line1, line2, city, state, postalCode, countryCode, isPrimary));
        MarkUpdated(actorId);
    }

    public void AddContact(string name, string? title, string? email, string? phone, bool isPrimary, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("SUPPLIER_CONTACT_NAME_REQUIRED", "Contact name is required.");
        }

        if (isPrimary)
        {
            foreach (var existing in _contacts)
            {
                existing.ClearPrimary();
            }
        }

        var emailVo = string.IsNullOrWhiteSpace(email) ? null : Email.Create(email);
        _contacts.Add(new SupplierContact(Id, name.Trim(), title?.Trim(), emailVo, phone?.Trim(), isPrimary));
        MarkUpdated(actorId);
    }
}
