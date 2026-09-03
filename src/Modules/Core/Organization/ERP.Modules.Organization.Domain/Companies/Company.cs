using ERP.Modules.Organization.Domain.Companies.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Organization.Domain.Companies;

/// <summary>
/// Aggregate Root per specifications/core/Company.md. Represents an independent legal business
/// entity - one of the highest isolation boundaries in the platform. Currency/Language/Country/
/// Timezone existence validation is deferred to Phase 2 (those modules are out of this Phase 1
/// pass) - the ids are stored and trusted at the Application layer for now.
/// </summary>
public sealed class Company : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<CompanyAddress> _addresses = [];
    private readonly List<CompanySetting> _settings = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? ShortName { get; private set; }

    public string? EnglishName { get; private set; }

    public string? LegalName { get; private set; }

    public string BusinessNumber { get; private set; } = null!;

    public string TaxNumber { get; private set; } = null!;

    public Guid CurrencyId { get; private set; }

    public Guid LanguageId { get; private set; }

    public Guid CountryId { get; private set; }

    public Guid TimezoneId { get; private set; }

    public CompanyStatus Status { get; private set; }

    public IReadOnlyCollection<CompanyAddress> Addresses => _addresses.AsReadOnly();

    public IReadOnlyCollection<CompanySetting> Settings => _settings.AsReadOnly();

    private Company()
    {
    }

    private Company(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string businessNumber,
        string taxNumber,
        Guid currencyId,
        Guid languageId,
        Guid countryId,
        Guid timezoneId,
        Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        BusinessNumber = businessNumber;
        TaxNumber = taxNumber;
        CurrencyId = currencyId;
        LanguageId = languageId;
        CountryId = countryId;
        TimezoneId = timezoneId;
        Status = CompanyStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Company Create(
        Guid tenantId,
        string code,
        string name,
        string businessNumber,
        string taxNumber,
        Guid currencyId,
        Guid languageId,
        Guid countryId,
        Guid timezoneId,
        Guid createdBy)
    {
        if (code is null || code.Trim().Length is < 2 or > 20)
        {
            throw new DomainException("COMPANY_CODE_INVALID", "Company code must be between 2 and 20 characters.");
        }

        if (name is null || name.Trim().Length is < 2 or > 200)
        {
            throw new DomainException("COMPANY_NAME_INVALID", "Company name must be between 2 and 200 characters.");
        }

        if (string.IsNullOrWhiteSpace(businessNumber))
        {
            throw new DomainException("BUSINESS_NUMBER_REQUIRED", "Business number is required.");
        }

        if (string.IsNullOrWhiteSpace(taxNumber))
        {
            throw new DomainException("TAX_NUMBER_REQUIRED", "Tax number is required.");
        }

        var company = new Company(
            Guid.NewGuid(),
            tenantId,
            code.Trim().ToUpperInvariant(),
            name.Trim(),
            businessNumber.Trim(),
            taxNumber.Trim(),
            currencyId,
            languageId,
            countryId,
            timezoneId,
            createdBy);

        company.RaiseDomainEvent(new CompanyCreated(company.Id, company.TenantId, company.Code, company.Name));
        return company;
    }

    public void Update(string name, string? shortName, string? englishName, string? legalName, Guid actorId)
    {
        if (name is null || name.Trim().Length is < 2 or > 200)
        {
            throw new DomainException("COMPANY_NAME_INVALID", "Company name must be between 2 and 200 characters.");
        }

        Name = name.Trim();
        ShortName = shortName?.Trim();
        EnglishName = englishName?.Trim();
        LegalName = legalName?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanyUpdated(Id));
    }

    public void SubmitForApproval(Guid actorId)
    {
        if (Status != CompanyStatus.Draft)
        {
            throw new BusinessRuleViolationException("COMPANY_INVALID_TRANSITION", "Only a Draft company can be submitted for approval.");
        }

        Status = CompanyStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanySubmittedForApproval(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (CompanyStatus.PendingApproval or CompanyStatus.Suspended))
        {
            throw new BusinessRuleViolationException(
                "COMPANY_INVALID_TRANSITION", "Only a PendingApproval or Suspended company can become Active.");
        }

        Status = CompanyStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanyActivated(Id));
    }

    public void Suspend(Guid actorId)
    {
        if (Status != CompanyStatus.Active)
        {
            throw new BusinessRuleViolationException("COMPANY_INVALID_TRANSITION", "Only an Active company can be suspended.");
        }

        Status = CompanyStatus.Suspended;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanySuspended(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != CompanyStatus.Active)
        {
            throw new BusinessRuleViolationException("COMPANY_INVALID_TRANSITION", "Only an Active company can become Inactive.");
        }

        Status = CompanyStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanyDeactivated(Id));
    }

    /// <summary>Archived is terminal - "No transition allowed" (Company.md).</summary>
    public void Archive(Guid actorId)
    {
        if (Status != CompanyStatus.Inactive)
        {
            throw new BusinessRuleViolationException("COMPANY_INVALID_TRANSITION", "Only an Inactive company can be archived.");
        }

        Status = CompanyStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new CompanyArchived(Id));
    }

    public bool CanTransactBusiness() => Status == CompanyStatus.Active;

    public void AddAddress(string line1, string? line2, string city, string? state, string postalCode, string countryCode, bool isPrimary, Guid actorId)
    {
        if (isPrimary)
        {
            foreach (var existing in _addresses)
            {
                existing.ClearPrimary();
            }
        }

        _addresses.Add(new CompanyAddress(Id, line1, line2, city, state, postalCode, countryCode, isPrimary));
        MarkUpdated(actorId);
    }

    public void SetSetting(string key, string value, Guid actorId)
    {
        var existing = _settings.FirstOrDefault(s => s.Key == key);

        if (existing is not null)
        {
            existing.UpdateValue(value);
        }
        else
        {
            _settings.Add(new CompanySetting(Id, key, value));
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new CompanySettingChanged(Id, key));
    }
}
