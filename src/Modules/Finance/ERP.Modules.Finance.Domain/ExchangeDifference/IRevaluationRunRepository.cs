namespace ERP.Modules.Finance.Domain.ExchangeDifference;

public interface IRevaluationRunRepository
{
    Task<RevaluationRun?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<RevaluationRun?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string runNumber, Guid? excludeRunId = null, CancellationToken cancellationToken = default);

    /// <summary>Every idempotency key currently claimed by a Posted, not-Reversed Result in this Company -
    /// backs the Preview/Post application-layer pre-check that turns an already-revalued candidate into a clean
    /// Skipped line instead of a raw unique-index violation (Idempotency). The index itself remains the
    /// backstop for the concurrent case this check cannot cover.</summary>
    Task<IReadOnlyList<string>> GetClaimedIdempotencyKeysAsync(Guid companyId, CancellationToken cancellationToken = default);

    /// <summary>The rate the given Account was last carried at - the RevaluationRate of the most recent Posted,
    /// not-Reversed Result for this (Company, Account, Currency). Null means the Account has never been
    /// revalued, so the caller falls back to the Fiscal Period's own opening rate (see the spec's own
    /// "The Functional-Currency Model This Platform Actually Has").</summary>
    Task<decimal?> GetLastPostedRevaluationRateAsync(
        Guid companyId, Guid accountId, Guid currencyId, CancellationToken cancellationToken = default);

    /// <summary>Every Posted, not-Reversed Result in one Fiscal Period - backs the Exchange Gain/Loss and
    /// Revaluation Status read models (Reporting Requirements).</summary>
    Task<IReadOnlyList<RevaluationRun>> GetPostedByFiscalPeriodAsync(
        Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(RevaluationRun revaluationRun);

    void Update(RevaluationRun revaluationRun);
}
