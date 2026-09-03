using ERP.Modules.Tax.Domain.TaxProfiles.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Tax.Domain.TaxProfiles;

/// <summary>
/// Aggregate Root. Follows the Customer module's reference architecture (see Customer/README.md).
/// Company-owned - tax jurisdiction and registration depend on the legal entity (Company), matching
/// specifications/core/Company.md's per-Company tax profile.
/// </summary>
public sealed class TaxProfile : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<TaxRate> _rates = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public TaxType Type { get; private set; }

    public TaxProfileStatus Status { get; private set; }

    public IReadOnlyCollection<TaxRate> Rates => _rates.AsReadOnly();

    private TaxProfile()
    {
    }

    private TaxProfile(Guid id, Guid tenantId, Guid companyId, string code, string name, TaxType type, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        Name = name;
        Type = type;
        Status = TaxProfileStatus.Draft;
        MarkCreated(createdBy);
    }

    public static TaxProfile Create(Guid tenantId, Guid companyId, string code, string name, TaxType type, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("TAX_PROFILE_CODE_REQUIRED", "Tax profile code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("TAX_PROFILE_NAME_REQUIRED", "Tax profile name is required.");
        }

        var profile = new TaxProfile(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), name.Trim(), type, createdBy);
        profile.RaiseDomainEvent(new TaxProfileCreated(profile.Id, profile.TenantId, profile.CompanyId, profile.Code, profile.Name));
        return profile;
    }

    public void Update(string name, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("TAX_PROFILE_NAME_REQUIRED", "Tax profile name is required.");
        }

        Name = name.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxProfileUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (TaxProfileStatus.Draft or TaxProfileStatus.Inactive))
        {
            throw new BusinessRuleViolationException("TAX_PROFILE_INVALID_TRANSITION", "Only a Draft or Inactive tax profile can become Active.");
        }

        Status = TaxProfileStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxProfileActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != TaxProfileStatus.Active)
        {
            throw new BusinessRuleViolationException("TAX_PROFILE_INVALID_TRANSITION", "Only an Active tax profile can become Inactive.");
        }

        Status = TaxProfileStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxProfileDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != TaxProfileStatus.Inactive)
        {
            throw new BusinessRuleViolationException("TAX_PROFILE_INVALID_TRANSITION", "Only an Inactive tax profile can be archived.");
        }

        Status = TaxProfileStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new TaxProfileArchived(Id));
    }

    public bool IsUsable() => Status == TaxProfileStatus.Active;

    /// <summary>Historical rates are never overwritten - only superseded by a new effective-dated rate.</summary>
    public void AddRate(decimal rate, DateOnly effectiveDate, DateOnly? expiryDate, Guid actorId)
    {
        if (rate < 0)
        {
            throw new DomainException("TAX_RATE_INVALID", "Tax rate cannot be negative.");
        }

        if (expiryDate is { } expiry && expiry < effectiveDate)
        {
            throw new DomainException("TAX_RATE_EXPIRY_BEFORE_EFFECTIVE", "Expiry date cannot be before the effective date.");
        }

        if (_rates.Any(r => r.EffectiveDate == effectiveDate))
        {
            throw new BusinessRuleViolationException(
                "TAX_RATE_IMMUTABLE", $"A tax rate effective {effectiveDate:yyyy-MM-dd} already exists and cannot be overwritten.");
        }

        _rates.Add(new TaxRate(Id, rate, effectiveDate, expiryDate));
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxRateAdded(Id, rate, effectiveDate));
    }

    public TaxRate? GetRateAsOf(DateOnly date) =>
        _rates
            .Where(r => r.EffectiveDate <= date && (r.ExpiryDate == null || r.ExpiryDate >= date))
            .OrderByDescending(r => r.EffectiveDate)
            .FirstOrDefault();
}
