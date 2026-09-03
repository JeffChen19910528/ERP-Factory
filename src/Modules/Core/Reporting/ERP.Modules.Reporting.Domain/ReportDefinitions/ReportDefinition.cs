using ERP.Modules.Reporting.Domain.ReportDefinitions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

/// <summary>
/// Aggregate Root - one administratively-configured report definition. Tenant-owned (mirrors RuleEngine's
/// RuleDefinition scope: a report is a platform/tenant-level configuration, not duplicated per Company).
///
/// A ReportDefinition never contains raw SQL or a dynamic expression (security-standard.md). Instead it
/// references a <see cref="ProviderKey"/> - the key of an <c>IReportDataProvider</c> registered by some
/// module (Application layer's IReportDataProviderRegistry resolves it at run time) - and declares its own
/// <see cref="Parameters"/> (validated against the provider's declared parameter schema by the Application
/// layer at Create/Update time, not here in Domain, since Domain must not depend on the provider registry)
/// plus a <see cref="Template"/> describing layout/formatting only.
///
/// Only a Draft ReportDefinition may have its ProviderKey/Parameters/Template edited. Standard
/// Draft -> Active <-> Inactive -> Archived lifecycle, one domain event per transition.
/// </summary>
public sealed class ReportDefinition : TenantOwnedAggregateRoot<Guid>
{
    private readonly List<ReportParameter> _parameters = [];

    public string Code { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public string? Description { get; private set; }

    public string ProviderKey { get; private set; } = null!;

    public ReportTemplate Template { get; private set; } = null!;

    public ReportDefinitionStatus Status { get; private set; }

    public IReadOnlyCollection<ReportParameter> Parameters => _parameters.AsReadOnly();

    private ReportDefinition()
    {
    }

    private ReportDefinition(
        Guid id,
        Guid tenantId,
        string code,
        string name,
        string? description,
        string providerKey,
        ReportTemplate template,
        Guid createdBy)
        : base(id, tenantId)
    {
        Code = code;
        Name = name;
        Description = description;
        ProviderKey = providerKey;
        Template = template;
        Status = ReportDefinitionStatus.Draft;
        MarkCreated(createdBy);
    }

    public static ReportDefinition Create(
        Guid tenantId,
        string code,
        string name,
        string? description,
        string providerKey,
        ReportTemplate template,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("REPORT_DEFINITION_CODE_REQUIRED", "Report definition code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("REPORT_DEFINITION_NAME_REQUIRED", "Report definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(providerKey))
        {
            throw new DomainException("REPORT_DEFINITION_PROVIDER_KEY_REQUIRED", "Report definition provider key is required.");
        }

        ArgumentNullException.ThrowIfNull(template);

        var definition = new ReportDefinition(
            Guid.NewGuid(), tenantId, code.Trim().ToUpperInvariant(), name.Trim(), description?.Trim(),
            providerKey.Trim(), template, createdBy);

        definition.RaiseDomainEvent(new ReportDefinitionCreated(definition.Id, definition.TenantId, definition.Code, definition.ProviderKey));
        return definition;
    }

    public void Update(string name, string? description, string providerKey, ReportTemplate template, Guid actorId)
    {
        EnsureDraft();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("REPORT_DEFINITION_NAME_REQUIRED", "Report definition name is required.");
        }

        if (string.IsNullOrWhiteSpace(providerKey))
        {
            throw new DomainException("REPORT_DEFINITION_PROVIDER_KEY_REQUIRED", "Report definition provider key is required.");
        }

        ArgumentNullException.ThrowIfNull(template);

        Name = name.Trim();
        Description = description?.Trim();
        ProviderKey = providerKey.Trim();
        Template = template;

        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportDefinitionUpdated(Id));
    }

    public void ReplaceParameters(IEnumerable<(string Name, ReportParameterType DataType, bool Required, string? DefaultValue)> parameters, Guid actorId)
    {
        EnsureDraft();

        _parameters.Clear();
        foreach (var (name, dataType, required, defaultValue) in parameters)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new DomainException("REPORT_PARAMETER_NAME_REQUIRED", "Report parameter name is required.");
            }

            _parameters.Add(new ReportParameter(Id, name.Trim(), dataType, required, defaultValue));
        }

        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportDefinitionUpdated(Id));
    }

    public void Activate(Guid actorId)
    {
        if (Status is not (ReportDefinitionStatus.Draft or ReportDefinitionStatus.Inactive))
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_INVALID_TRANSITION", "Only a Draft or Inactive report definition can become Active.");
        }

        if (Template.Columns.Count == 0)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_NO_COLUMNS", "A report definition requires at least one template column before it can be activated.");
        }

        Status = ReportDefinitionStatus.Active;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportDefinitionActivated(Id));
    }

    public void Deactivate(Guid actorId)
    {
        if (Status != ReportDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_INVALID_TRANSITION", "Only an Active report definition can become Inactive.");
        }

        Status = ReportDefinitionStatus.Inactive;
        MarkUpdated(actorId);
        RaiseDomainEvent(new ReportDefinitionDeactivated(Id));
    }

    public void Archive(Guid actorId)
    {
        if (Status != ReportDefinitionStatus.Inactive)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_INVALID_TRANSITION", "Only an Inactive report definition can be archived.");
        }

        Status = ReportDefinitionStatus.Archived;
        MarkDeleted(actorId);
        RaiseDomainEvent(new ReportDefinitionArchived(Id));
    }

    private void EnsureDraft()
    {
        if (Status != ReportDefinitionStatus.Draft)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_NOT_DRAFT", "Only a Draft report definition can be modified.");
        }
    }
}
