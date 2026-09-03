using ERP.Modules.Finance.Application.Budget.Dtos;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;
using BudgetVersionEntity = global::ERP.Modules.Finance.Domain.Budget.BudgetVersion;

namespace ERP.Modules.Finance.Application.Budget.Mapping;

public static class BudgetMapping
{
    public static BudgetVersionDto ToDto(this BudgetVersionEntity version) =>
        new(
            version.Id, version.VersionNumber, version.Status.ToString(), version.IsCurrent, version.CreatedFromVersionId,
            version.TotalAmount,
            version.Lines
                .Select(l => new BudgetLineDto(
                    l.Id, l.AccountId, l.FiscalPeriodId, l.DepartmentId, l.CostCenter, l.Project, l.CurrencyId, l.Amount,
                    l.Category.ToString()))
                .ToList());

    public static BudgetDefinitionDto ToDto(this BudgetDefinitionAggregate definition)
    {
        var currentVersion = definition.CurrentVersion;

        return new BudgetDefinitionDto(
            definition.Id, definition.Name, definition.FiscalYearId, definition.Scenario.ToString(), definition.Status.ToString(),
            definition.Description, definition.WorkflowInstanceId, definition.RejectionReason, currentVersion.Id,
            currentVersion.VersionNumber, currentVersion.TotalAmount,
            definition.Versions.OrderBy(v => v.VersionNumber).Select(ToDto).ToList());
    }
}
