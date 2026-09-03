namespace ERP.Modules.Finance.Domain.AccountsReceivable;

public interface ICustomerInvoiceRepository
{
    Task<CustomerInvoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerInvoice?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string invoiceNumber, Guid? excludeInvoiceId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerInvoice>> GetApprovedByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerInvoice>> GetApprovedByCustomerAsync(
        Guid companyId, Guid customerId, CancellationToken cancellationToken = default);

    /// <summary>Backs Financial Closing's own ClosingReadinessService NoPendingCustomerInvoices check
    /// (docs/specifications/usecases/finance/FinancialClosing.md, Closing Checklist) - count of Draft/
    /// PendingApproval Customer Invoices referencing this FiscalPeriodId.</summary>
    Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default);

    void Add(CustomerInvoice invoice);

    void Update(CustomerInvoice invoice);
}
