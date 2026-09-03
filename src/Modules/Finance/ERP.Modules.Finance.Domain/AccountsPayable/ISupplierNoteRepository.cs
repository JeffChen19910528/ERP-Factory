namespace ERP.Modules.Finance.Domain.AccountsPayable;

public interface ISupplierNoteRepository
{
    Task<SupplierNote?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SupplierNote?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string noteNumber, Guid? excludeNoteId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupplierNote>> GetApprovedBySupplierInvoiceIdAsync(Guid supplierInvoiceId, CancellationToken cancellationToken = default);

    void Add(SupplierNote note);

    void Update(SupplierNote note);
}
