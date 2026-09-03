namespace ERP.Modules.Finance.Domain.AccountsPayable;

public interface ISupplierInvoiceRepository
{
    Task<SupplierInvoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SupplierInvoice?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string invoiceNumber, Guid? excludeInvoiceId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupplierInvoice>> GetApprovedByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupplierInvoice>> GetApprovedBySupplierAsync(
        Guid companyId, Guid supplierId, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoPendingSupplierInvoices check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - count of Draft/
    /// PendingApproval Supplier Invoices referencing this FiscalPeriodId.</summary>
    Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(SupplierInvoice invoice);

    void Update(SupplierInvoice invoice);
}
