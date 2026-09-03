using Microsoft.EntityFrameworkCore;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;
using CustomerInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceStatus;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class CustomerInvoiceRepository(FinanceDbContext dbContext) : EfRepository<CustomerInvoiceAggregate, Guid>(dbContext), ICustomerInvoiceRepository
{
    public async override Task<CustomerInvoiceAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<CustomerInvoiceAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string invoiceNumber, Guid? excludeInvoiceId = null, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.AnyAsync(
            i => i.CompanyId == companyId && i.InvoiceNumber == invoiceNumber && (excludeInvoiceId == null || i.Id != excludeInvoiceId),
            cancellationToken);

    public async Task<IReadOnlyList<CustomerInvoiceAggregate>> GetApprovedByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.Include(i => i.Lines)
            .Where(i => i.CompanyId == companyId && i.Status == CustomerInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CustomerInvoiceAggregate>> GetApprovedByCustomerAsync(
        Guid companyId, Guid customerId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.Include(i => i.Lines)
            .Where(i => i.CompanyId == companyId && i.CustomerId == customerId && i.Status == CustomerInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

    public async Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.CustomerInvoices.CountAsync(
            i => i.CompanyId == companyId && i.FiscalPeriodId == fiscalPeriodId
                && (i.Status == CustomerInvoiceStatus.Draft || i.Status == CustomerInvoiceStatus.PendingApproval),
            cancellationToken);
}
