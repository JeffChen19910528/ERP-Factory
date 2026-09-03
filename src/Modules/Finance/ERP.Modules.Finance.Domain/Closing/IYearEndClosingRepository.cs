namespace ERP.Modules.Finance.Domain.Closing;

public interface IYearEndClosingRepository
{
    Task<YearEndClosing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<YearEndClosing?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    /// <summary>Backs Business Rule 2/9's own idempotency guard (YEAR_END_CLOSING_ALREADY_PENDING) - true when
    /// another PendingApproval attempt already exists for this FiscalYearId.</summary>
    Task<bool> HasPendingAttemptAsync(Guid companyId, Guid fiscalYearId, CancellationToken cancellationToken = default);

    void Add(YearEndClosing yearEndClosing);

    void Update(YearEndClosing yearEndClosing);
}
