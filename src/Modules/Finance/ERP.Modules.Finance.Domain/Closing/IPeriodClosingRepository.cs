namespace ERP.Modules.Finance.Domain.Closing;

public interface IPeriodClosingRepository
{
    Task<PeriodClosing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PeriodClosing?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    /// <summary>Backs Business Rule 2/9's own idempotency guard (PERIOD_CLOSING_ALREADY_PENDING) - true when
    /// another PendingApproval attempt already exists for this FiscalPeriodId.</summary>
    Task<bool> HasPendingAttemptAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    /// <summary>Backs YearEndClosing's own readiness check (docs/specifications/usecases/finance/
    /// FinancialClosing.md, "Closing Checklist - Year-End Closing's own checklist") - true when every id in
    /// <paramref name="fiscalPeriodIds"/> has at least one Executed PeriodClose PeriodClosing row.</summary>
    Task<bool> HasExecutedPeriodCloseForEveryPeriodAsync(
        Guid companyId, IReadOnlyCollection<Guid> fiscalPeriodIds, CancellationToken cancellationToken = default);

    void Add(PeriodClosing periodClosing);

    void Update(PeriodClosing periodClosing);
}
