using ERP.SharedKernel.Domain;

namespace ERP.Modules.ImportExport.Domain.ExportBatches;

/// <summary>Owned child entity - one resolved (Name, Value) filter parameter the export was run with, mirroring ReportExecutionParameter's shape.</summary>
public sealed class ExportBatchParameter : Entity<Guid>
{
    public Guid ExportBatchId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private ExportBatchParameter()
    {
    }

    internal ExportBatchParameter(Guid exportBatchId, string name, string value)
        : base(Guid.NewGuid())
    {
        ExportBatchId = exportBatchId;
        Name = name;
        Value = value;
    }
}
