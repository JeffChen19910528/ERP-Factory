using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

/// <summary>Every read eagerly loads the whole Version/Line tree: every mutation on this aggregate is routed
/// through its current Version, so a partially-loaded Definition could not enforce its own invariants
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 2).</summary>
public sealed class BudgetDefinitionRepository(FinanceDbContext dbContext)
    : EfRepository<BudgetDefinitionAggregate, Guid>(dbContext), IBudgetDefinitionRepository
{
    public async override Task<BudgetDefinitionAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.BudgetDefinitions
            .Include(d => d.Versions)
            .ThenInclude(v => v.Lines)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<BudgetDefinitionAggregate?> GetByWorkflowInstanceIdAsync(
        Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.BudgetDefinitions
            .Include(d => d.Versions)
            .ThenInclude(v => v.Lines)
            .FirstOrDefaultAsync(d => d.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    /// <summary>
    /// Budget is this module's first aggregate that adds owned children (a new BudgetLine, or a whole new
    /// BudgetVersion on Revision) to an <em>already-persisted</em> root, which makes EfRepository's default
    /// <c>DbSet.Update</c> actively wrong here: forcing a state onto the owner cascades that state to every
    /// owned dependent, so a brand-new BudgetLine - which already carries its own Guid key - is painted
    /// Modified instead of Added and EF emits an UPDATE against a row that does not exist yet. For an
    /// aggregate the change tracker is already tracking, the tracker has itself detected exactly which rows
    /// are added, changed and orphaned, so the correct action is to leave it alone. A genuinely detached
    /// aggregate still goes through the shared base behavior unchanged.
    /// </summary>
    public override void Update(BudgetDefinitionAggregate budgetDefinition)
    {
        if (dbContext.Entry(budgetDefinition).State == EntityState.Detached)
        {
            base.Update(budgetDefinition);
        }
    }

    public async Task<bool> ExistsWithNameInCompanyAsync(
        Guid companyId, string name, Guid fiscalYearId, Guid? excludeBudgetDefinitionId = null, CancellationToken cancellationToken = default) =>
        await dbContext.BudgetDefinitions.AnyAsync(
            d => d.CompanyId == companyId
                && d.FiscalYearId == fiscalYearId
                && d.Name == name
                && (excludeBudgetDefinitionId == null || d.Id != excludeBudgetDefinitionId),
            cancellationToken);
}
