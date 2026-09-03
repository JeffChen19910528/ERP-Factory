using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.Modules.Barcode.Domain.Templates.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Domain.Templates;

/// <summary>
/// Aggregate Root. Defines a reusable barcode layout for one Symbology (see
/// docs/specifications/usecases/core/BarcodeFoundation.md). Gs1Elements are only meaningful when
/// Symbology == Gs1; FormatPattern is only meaningful otherwise (Business Rule 1). Barcode never owns
/// business data - this aggregate has no knowledge of Product/Warehouse/Bin/Lot/Batch/Serial/Shipment/
/// Goods Receipt at all (Business Rule 7).
/// </summary>
public sealed class BarcodeTemplate : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<Gs1ElementDefinition> _gs1Elements = [];

    public string Name { get; private set; } = null!;

    public BarcodeSymbology Symbology { get; private set; }

    public string? FormatPattern { get; private set; }

    public BarcodeTemplateStatus Status { get; private set; }

    public string? Remark { get; private set; }

    public IReadOnlyCollection<Gs1ElementDefinition> Gs1Elements => _gs1Elements.AsReadOnly();

    private BarcodeTemplate()
    {
    }

    private BarcodeTemplate(
        Guid id, Guid tenantId, Guid companyId, string name, BarcodeSymbology symbology, string? formatPattern,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Name = name;
        Symbology = symbology;
        FormatPattern = formatPattern;
        Status = BarcodeTemplateStatus.Active;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static BarcodeTemplate Create(
        Guid tenantId, Guid companyId, string name, BarcodeSymbology symbology, string? formatPattern,
        IReadOnlyCollection<Gs1ElementInput> gs1Elements, string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("BARCODE_TEMPLATE_NAME_REQUIRED", "Barcode Template name is required.");
        }

        if (symbology == BarcodeSymbology.Gs1)
        {
            if (gs1Elements.Count == 0)
            {
                throw new DomainException("BARCODE_TEMPLATE_GS1_ELEMENTS_REQUIRED", "A GS1 template requires at least one element.");
            }
        }
        else if (string.IsNullOrWhiteSpace(formatPattern))
        {
            throw new DomainException("BARCODE_TEMPLATE_FORMAT_PATTERN_REQUIRED", "A FormatPattern is required for non-GS1 symbologies.");
        }

        var template = new BarcodeTemplate(Guid.NewGuid(), tenantId, companyId, name.Trim(), symbology, formatPattern?.Trim(), remark?.Trim(), createdBy);

        if (symbology == BarcodeSymbology.Gs1)
        {
            template.ReplaceGs1Elements(gs1Elements);
        }

        template.RaiseDomainEvent(new BarcodeTemplateCreated(template.Id, tenantId, companyId, symbology));

        return template;
    }

    public void Update(string? formatPattern, IReadOnlyCollection<Gs1ElementInput> gs1Elements, string? remark, Guid actorId)
    {
        if (Symbology == BarcodeSymbology.Gs1)
        {
            if (gs1Elements.Count == 0)
            {
                throw new DomainException("BARCODE_TEMPLATE_GS1_ELEMENTS_REQUIRED", "A GS1 template requires at least one element.");
            }

            ReplaceGs1Elements(gs1Elements);
        }
        else if (string.IsNullOrWhiteSpace(formatPattern))
        {
            throw new DomainException("BARCODE_TEMPLATE_FORMAT_PATTERN_REQUIRED", "A FormatPattern is required for non-GS1 symbologies.");
        }

        FormatPattern = formatPattern?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new BarcodeTemplateUpdated(Id));
    }

    public void Activate(Guid actorId) => ChangeStatus(BarcodeTemplateStatus.Active, actorId);

    public void Deactivate(Guid actorId) => ChangeStatus(BarcodeTemplateStatus.Inactive, actorId);

    /// <summary>Blocked at the Application layer (BARCODE_TEMPLATE_IN_USE) if any BarcodeDefinition still
    /// references this Template - this aggregate itself has no knowledge of BarcodeDefinition, so it cannot
    /// enforce that check (Business Rule 10).</summary>
    public void Delete(Guid actorId)
    {
        MarkDeleted(actorId);
        RaiseDomainEvent(new BarcodeTemplateDeleted(Id));
    }

    private void ChangeStatus(BarcodeTemplateStatus newStatus, Guid actorId)
    {
        if (Status == newStatus)
        {
            return;
        }

        Status = newStatus;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BarcodeTemplateStatusChanged(Id, newStatus));
    }

    private void ReplaceGs1Elements(IReadOnlyCollection<Gs1ElementInput> elements)
    {
        foreach (var element in elements)
        {
            if (!Gs1ApplicationIdentifierCatalog.IsSupported(element.ApplicationIdentifier))
            {
                throw new DomainException(
                    "GS1_APPLICATION_IDENTIFIER_UNSUPPORTED",
                    $"Application Identifier '{element.ApplicationIdentifier}' is not in this platform's supported GS1 AI subset.");
            }
        }

        _gs1Elements.Clear();

        foreach (var element in elements)
        {
            var definition = Gs1ApplicationIdentifierCatalog.Get(element.ApplicationIdentifier);
            _gs1Elements.Add(new Gs1ElementDefinition(
                Id, element.ApplicationIdentifier, element.FieldName, element.Order, definition.IsFixedLength, definition.FixedLength));
        }
    }
}
