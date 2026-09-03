using ERP.SharedKernel.Domain;

namespace ERP.Modules.RfDevice.Domain.ScanCommands;

/// <summary>Owned child of RfScanCommand - one Key/Value pair per field Barcode Foundation's Parse
/// returned.</summary>
public sealed class RfScanCommandField : Entity<Guid>
{
    public Guid RfScanCommandId { get; private set; }

    public string Key { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private RfScanCommandField()
    {
    }

    internal RfScanCommandField(Guid rfScanCommandId, string key, string value)
        : base(Guid.NewGuid())
    {
        RfScanCommandId = rfScanCommandId;
        Key = key;
        Value = value;
    }
}
