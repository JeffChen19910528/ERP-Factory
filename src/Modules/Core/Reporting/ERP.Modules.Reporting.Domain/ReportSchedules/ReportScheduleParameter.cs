using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportSchedules;

/// <summary>Owned child entity - one fixed (Name, Value) parameter pair supplied every time the schedule fires.</summary>
public sealed class ReportScheduleParameter : Entity<Guid>
{
    public Guid ReportScheduleId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Value { get; private set; } = null!;

    private ReportScheduleParameter()
    {
    }

    internal ReportScheduleParameter(Guid reportScheduleId, string name, string value)
        : base(Guid.NewGuid())
    {
        ReportScheduleId = reportScheduleId;
        Name = name;
        Value = value;
    }
}
