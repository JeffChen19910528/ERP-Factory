using Microsoft.EntityFrameworkCore;
using CustomerNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;
using CustomerNoteStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteStatus;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CustomerNoteRepository(FinanceDbContext dbContext) : EfRepository<CustomerNoteAggregate, Guid>(dbContext), ICustomerNoteRepository
{
    public async override Task<CustomerNoteAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerNotes.Include(n => n.Lines).FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

    public async Task<CustomerNoteAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerNotes.Include(n => n.Lines).FirstOrDefaultAsync(n => n.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string noteNumber, Guid? excludeNoteId = null, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerNotes.AnyAsync(
            n => n.CompanyId == companyId && n.NoteNumber == noteNumber && (excludeNoteId == null || n.Id != excludeNoteId), cancellationToken);

    public async Task<IReadOnlyList<CustomerNoteAggregate>> GetApprovedByCustomerInvoiceIdAsync(
        Guid customerInvoiceId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerNotes.Include(n => n.Lines)
            .Where(n => n.CustomerInvoiceId == customerInvoiceId && n.Status == CustomerNoteStatus.Approved)
            .ToListAsync(cancellationToken);

}
