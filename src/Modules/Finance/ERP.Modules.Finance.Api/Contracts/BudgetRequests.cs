using ERP.Modules.Finance.Application.Budget.Dtos;
using BudgetScenario = global::ERP.Modules.Finance.Domain.Budget.BudgetScenario;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateBudgetDefinitionRequest(string Name, Guid FiscalYearId, BudgetScenario Scenario, string? Description);

public sealed record AddBudgetLineRequest(BudgetLineRequest Line);

public sealed record AllocateBudgetLinesRequest(IReadOnlyList<BudgetLineRequest> Lines);
