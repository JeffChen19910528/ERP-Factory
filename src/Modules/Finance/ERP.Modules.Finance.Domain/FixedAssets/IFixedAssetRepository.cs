namespace ERP.Modules.Finance.Domain.FixedAssets;

public interface IFixedAssetRepository
{
    Task<FixedAsset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Backs both FixedAssetCapitalizationWorkflowOutcomeHandler and
    /// FixedAssetDisposalWorkflowOutcomeHandler - only one of Capitalization/Disposal is ever pending on a
    /// given Asset at a time, since Capitalize/Dispose/Retire/RejectCapitalization/RejectDisposal all clear or
    /// leave WorkflowInstanceId in a state where a stale value is harmless (Domain Model).</summary>
    Task<FixedAsset?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string assetNumber, Guid? excludeAssetId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoPendingFixedAssetTransactions check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - count of FixedAssets
    /// with a non-null WorkflowInstanceId (Capitalization or Disposal outstanding) whose staged
    /// PendingFiscalPeriodId equals this FiscalPeriodId.</summary>
    Task<int> CountPendingTransactionsByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(FixedAsset asset);

    void Update(FixedAsset asset);
}
