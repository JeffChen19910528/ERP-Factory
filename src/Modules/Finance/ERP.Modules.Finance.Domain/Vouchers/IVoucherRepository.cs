namespace ERP.Modules.Finance.Domain.Vouchers;

public interface IVoucherRepository
{
    Task<Voucher?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Voucher?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string voucherNumber, Guid? excludeVoucherId = null, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoDraftOrPendingVouchers check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - count of Draft/
    /// PendingApproval Vouchers referencing this FiscalPeriodId.</summary>
    Task<int> CountOutstandingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(Voucher voucher);

    void Update(Voucher voucher);
}
