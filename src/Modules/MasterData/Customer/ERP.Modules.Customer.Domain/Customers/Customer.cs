using ERP.Modules.Customer.Domain.Customers.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Customer.Domain.Customers;

/// <summary>
/// Aggregate Root. Reference architecture for every Master Data module in Phase 2 - Supplier,
/// Product, Warehouse, Currency, Tax and PriceList all follow this exact shape (private constructor +
/// Create() factory, enum-backed Status with explicit transition methods, owned child entity
/// collections, MarkCreated/MarkUpdated/MarkDeleted from AggregateRoot, one DomainEvent per
/// transition). No specification file exists for Customer yet (specifications/core/ only has
/// Company.md and User.md) - business rules here are inferred from
/// knowledge/decision-tree/customer-credit-check.md, knowledge/sales/sales-domain-knowledge.md and
/// rules/sales/discount.rule.md, and documented per-field below and in the module README.
/// </summary>
public sealed class Customer : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<CustomerAddress> _addresses = [];
    private readonly List<CustomerContact> _contacts = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? ShortName { get; private set; }

    public CustomerType Type { get; private set; }

    public CustomerCategory Category { get; private set; }

    public string? TaxNumber { get; private set; }

    public string? BusinessNumber { get; private set; }

    public CustomerStatus Status { get; private set; }

    public decimal CreditLimit { get; private set; }

    public CreditRating CreditRating { get; private set; }

    public string? BlockedReason { get; private set; }

    public Guid? PreferredCurrencyId { get; private set; }

    public Guid? PreferredWarehouseId { get; private set; }

    public Guid? PreferredTaxProfileId { get; private set; }

    public IReadOnlyCollection<CustomerAddress> Addresses => _addresses.AsReadOnly();

    public IReadOnlyCollection<CustomerContact> Contacts => _contacts.AsReadOnly();

    private Customer()
    {
    }

    private Customer(
        Guid id, Guid tenantId, Guid companyId, string code, string name, CustomerType type, CustomerCategory category, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        Category = category;
        Status = CustomerStatus.Draft;
        CreditLimit = 0m;
        CreditRating = CreditRating.Low;
        MarkCreated(createdBy);
    }

    public static Customer Create(
        Guid tenantId, Guid companyId, string code, string name, CustomerType type, CustomerCategory category, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("CUSTOMER_CODE_REQUIRED", "Customer code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("CUSTOMER_NAME_REQUIRED", "Customer name is required.");
        }

        var customer = new Customer(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, category, createdBy);
        customer.RaiseDomainEvent(new CustomerCreated(customer.Id, customer.TenantId, customer.CompanyId, customer.Code, customer.Name));
        return customer;
    }

    public void Update(string name, string? shortName, string? taxNumber, string? businessNumber, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("CUSTOMER_NAME_REQUIRED", "Customer name is required.");
        }

        Name = name.Trim();
        ShortName = shortName?.Trim();
        TaxNumber = taxNumber?.Trim();
        BusinessNumber = businessNumber?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerUpdated(Id));
    }

    public void SetPreferences(Guid? currencyId, Guid? warehouseId, Guid? taxProfileId, Guid actorId)
    {
        PreferredCurrencyId = currencyId;
        PreferredWarehouseId = warehouseId;
        PreferredTaxProfileId = taxProfileId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (CustomerStatus.Draft or CustomerStatus.Inactive))
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID_TRANSITION", "Only a Draft or Inactive customer can become Active.");
        }

        Status = CustomerStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerActivated(Id));
    }

    /// <summary>"Blocked customer - Never approved" (customer-credit-check.md).</summary>
    public void Block(string reason, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("CUSTOMER_BLOCK_REASON_REQUIRED", "A reason is required to block a customer.");
        }

        if (Status != CustomerStatus.Active)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID_TRANSITION", "Only an Active customer can be blocked.");
        }

        Status = CustomerStatus.Blocked;
        BlockedReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerBlocked(Id, BlockedReason));
    }

    public void Unblock(Guid actorId)
    {
        if (Status != CustomerStatus.Blocked)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID_TRANSITION", "Only a Blocked customer can be unblocked.");
        }

        Status = CustomerStatus.Active;
        BlockedReason = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerUnblocked(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CustomerStatus.Active)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID_TRANSITION", "Only an Active customer can become Inactive.");
        }

        Status = CustomerStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerDeactivated(Id));
    }

    /// <summary>Archived is terminal, mirroring Company.md's lifecycle shape.</summary>
    public void Archive(Guid actorId)
    {
        if (Status != CustomerStatus.Inactive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVALID_TRANSITION", "Only an Inactive customer can be archived.");
        }

        Status = CustomerStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new CustomerArchived(Id));
    }

    public bool CanTransact() => Status == CustomerStatus.Active;

    public void ChangeCreditLimit(decimal newCreditLimit, Guid actorId)
    {
        if (newCreditLimit < 0)
        {
            throw new DomainException("CUSTOMER_CREDIT_LIMIT_INVALID", "Credit limit cannot be negative.");
        }

        CreditLimit = newCreditLimit;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerCreditLimitChanged(Id, newCreditLimit));
    }

    public void ChangeCreditRating(CreditRating newRating, Guid actorId)
    {
        CreditRating = newRating;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerCreditRatingChanged(Id, newRating));
    }

    public void AddAddress(
        CustomerAddressType type, string line1, string? line2, string city, string? state, string postalCode, string countryCode,
        bool isPrimary, Guid actorId)
    {
        if (isPrimary)
        {
            foreach (var existing in _addresses.Where(a => a.Type == type))
            {
                existing.ClearPrimary();
            }
        }

        _addresses.Add(new CustomerAddress(Id, type, line1, line2, city, state, postalCode, countryCode, isPrimary));
        MarkUpdated(actorId);
    }

    public void AddContact(string name, string? title, string? email, string? phone, bool isPrimary, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("CUSTOMER_CONTACT_NAME_REQUIRED", "Contact name is required.");
        }

        if (isPrimary)
        {
            foreach (var existing in _contacts)
            {
                existing.ClearPrimary();
            }
        }

        var emailVo = string.IsNullOrWhiteSpace(email) ? null : Email.Create(email);
        _contacts.Add(new CustomerContact(Id, name.Trim(), title?.Trim(), emailVo, phone?.Trim(), isPrimary));
        MarkUpdated(actorId);
    }
}
