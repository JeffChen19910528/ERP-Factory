using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportExecutions;

/// <summary>Owned child entity - one resolved (Name, Value) parameter pair the execution was run with (immutable audit record of the actual inputs used).</summary>
public sealed class ReportExecutionParameter : Entity<Guid>
{
    public Guid ReportExecutionId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private ReportExecutionParameter()
    {
    }

    internal ReportExecutionParameter(Guid reportExecutionId, string name, string value)
        : base(Guid.NewGuid())
    {
        ReportExecutionId = reportExecutionId;
        Name = name;
        Value = value;
    }
}
