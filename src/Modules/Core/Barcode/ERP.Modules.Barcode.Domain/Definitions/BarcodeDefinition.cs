using ERP.Modules.Barcode.Domain.Definitions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Domain.Definitions;

/// <summary>
/// Aggregate Root. Maps a business EntityType (plain string, e.g. "MasterData.Product" - the same
/// discriminator convention Attachment Foundation established) to the BarcodeTemplate it uses by default
/// (see docs/specifications/usecases/core/BarcodeFoundation.md). Never validates EntityType against any
/// other module (Business Rule 7) - Barcode never owns business data.
/// </summary>
public sealed class BarcodeDefinition : CompanyOwnedAggregateRoot<Guid>
{
    public string EntityType { get; private set; } = null!;

    public Guid BarcodeTemplateId { get; private set; }

    public bool IsDefault { get; private set; }

    private BarcodeDefinition()
    {
    }

    private BarcodeDefinition(Guid id, Guid tenantId, Guid companyId, string entityType, Guid barcodeTemplateId, bool isDefault, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        EntityType = entityType;
        BarcodeTemplateId = barcodeTemplateId;
        IsDefault = isDefault;
        MarkCreated(createdBy);
    }

    public static BarcodeDefinition Create(Guid tenantId, Guid companyId, string entityType, Guid barcodeTemplateId, bool isDefault, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new DomainException("BARCODE_DEFINITION_ENTITY_TYPE_REQUIRED", "EntityType is required.");
        }

        if (barcodeTemplateId == Guid.Empty)
        {
            throw new DomainException("BARCODE_DEFINITION_TEMPLATE_REQUIRED", "A Barcode Template is required.");
        }

        var definition = new BarcodeDefinition(Guid.NewGuid(), tenantId, companyId, entityType.Trim(), barcodeTemplateId, isDefault, createdBy);

        definition.RaiseDomainEvent(new BarcodeDefinitionCreated(definition.Id, tenantId, companyId, definition.EntityType, barcodeTemplateId, isDefault));

        return definition;
    }

    public void SetDefault(Guid actorId)
    {
        if (IsDefault)
        {
            return;
        }

        IsDefault = true;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BarcodeDefinitionDefaultChanged(Id, true));
    }

    public void ClearDefault(Guid actorId)
    {
        if (!IsDefault)
        {
            return;
        }

        IsDefault = false;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BarcodeDefinitionDefaultChanged(Id, false));
    }

    public void Delete(Guid actorId)
    {
        MarkDeleted(actorId);
        RaiseDomainEvent(new BarcodeDefinitionDeleted(Id));
    }
}
