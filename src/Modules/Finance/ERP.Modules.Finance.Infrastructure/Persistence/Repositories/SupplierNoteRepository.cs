using Microsoft.EntityFrameworkCore;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using SupplierNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;
using SupplierNoteStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteStatus;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class SupplierNoteRepository(FinanceDbContext dbContext) : EfRepository<SupplierNoteAggregate, Guid>(dbContext), ISupplierNoteRepository
{
    public async override Task<SupplierNoteAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierNotes.Include(n => n.Lines).FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<SupplierNoteAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierNotes.Include(n => n.Lines).FirstOrDefaultAsync(n => n.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string noteNumber, Guid? excludeNoteId = null, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierNotes.AnyAsync(
            n => n.CompanyId == companyId && n.NoteNumber == noteNumber && (excludeNoteId == null || n.Id != excludeNoteId), cancellationToken);

    public async Task<IReadOnlyList<SupplierNoteAggregate>> GetApprovedBySupplierInvoiceIdAsync(
        Guid supplierInvoiceId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierNotes.Include(n => n.Lines)
            .Where(n => n.SupplierInvoiceId == supplierInvoiceId && n.Status == SupplierNoteStatus.Approved)
            .ToListAsync(cancellationToken);

}
