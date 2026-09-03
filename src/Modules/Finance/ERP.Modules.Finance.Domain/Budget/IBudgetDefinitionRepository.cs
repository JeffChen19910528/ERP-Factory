namespace ERP.Modules.Finance.Domain.Budget;

public interface IBudgetDefinitionRepository
{
    Task<BudgetDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Backs BudgetDefinitionWorkflowOutcomeHandler, the only place Approve/Reject are applied
    /// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 6).</summary>
    Task<BudgetDefinition?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNameInCompanyAsync(
        Guid companyId, string name, Guid fiscalYearId, Guid? excludeBudgetDefinitionId = null, CancellationToken cancellationToken = default);

    void Add(BudgetDefinition budgetDefinition);

    void Update(BudgetDefinition budgetDefinition);
}
