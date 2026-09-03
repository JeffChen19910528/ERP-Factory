namespace ERP.Modules.Finance.Domain.Depreciation;

public interface IDepreciationRunRepository
{
    Task<DepreciationRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<DepreciationRun?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string runNumber, Guid? excludeRunId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoPendingDepreciationRuns check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - count of Draft/
    /// PendingApproval Depreciation Runs referencing this FiscalPeriodId.</summary>
    Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(DepreciationRun run);

    void Update(DepreciationRun run);
}
