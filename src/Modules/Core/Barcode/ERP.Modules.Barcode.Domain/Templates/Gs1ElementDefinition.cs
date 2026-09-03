using ERP.SharedKernel.Domain;

namespace ERP.Modules.Barcode.Domain.Templates;

/// <summary>Owned child of BarcodeTemplate - only meaningful when the owning Template's Symbology is Gs1.
/// One entry per Application Identifier the template composes/parses, in output Order.</summary>
public sealed class Gs1ElementDefinition : Entity<Guid>
{
    public Guid BarcodeTemplateId { get; private set; }

    public string ApplicationIdentifier { get; private set; } = null!;

    public string FieldName { get; private set; } = null!;

    public int Order { get; private set; }

    public bool IsFixedLength { get; private set; }

    public int? FixedLength { get; private set; }

    private Gs1ElementDefinition()
    {
    }

    internal Gs1ElementDefinition(Guid barcodeTemplateId, string applicationIdentifier, string fieldName, int order, bool isFixedLength, int? fixedLength)
        : base(Guid.NewGuid())
    {
        BarcodeTemplateId = barcodeTemplateId;
        ApplicationIdentifier = applicationIdentifier;
        FieldName = fieldName;
        Order = order;
        IsFixedLength = isFixedLength;
        FixedLength = fixedLength;
    }
}
