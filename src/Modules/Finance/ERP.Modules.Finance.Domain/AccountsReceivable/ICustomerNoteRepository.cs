namespace ERP.Modules.Finance.Domain.AccountsReceivable;

public interface ICustomerNoteRepository
{
    Task<CustomerNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CustomerNote?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string noteNumber, Guid? excludeNoteId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CustomerNote>> GetApprovedByCustomerInvoiceIdAsync(Guid customerInvoiceId, CancellationToken cancellationToken = default);

    void Add(CustomerNote note);

    void Update(CustomerNote note);
}
