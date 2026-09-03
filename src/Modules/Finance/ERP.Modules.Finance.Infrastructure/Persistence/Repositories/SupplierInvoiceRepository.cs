using Microsoft.EntityFrameworkCore;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;
using SupplierInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceStatus;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class SupplierInvoiceRepository(FinanceDbContext dbContext) : EfRepository<SupplierInvoiceAggregate, Guid>(dbContext), ISupplierInvoiceRepository
{
    public async override Task<SupplierInvoiceAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<SupplierInvoiceAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.Include(i => i.Lines).FirstOrDefaultAsync(i => i.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string invoiceNumber, Guid? excludeInvoiceId = null, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.AnyAsync(
            i => i.CompanyId == companyId && i.InvoiceNumber == invoiceNumber && (excludeInvoiceId == null || i.Id != excludeInvoiceId),
            cancellationToken);

    public async Task<IReadOnlyList<SupplierInvoiceAggregate>> GetApprovedByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.Include(i => i.Lines)
            .Where(i => i.CompanyId == companyId && i.Status == SupplierInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SupplierInvoiceAggregate>> GetApprovedBySupplierAsync(
        Guid companyId, Guid supplierId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.Include(i => i.Lines)
            .Where(i => i.CompanyId == companyId && i.SupplierId == supplierId && i.Status == SupplierInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

    public async Task<int> CountPendingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierInvoices.CountAsync(
            i => i.CompanyId == companyId && i.FiscalPeriodId == fiscalPeriodId
                && (i.Status == SupplierInvoiceStatus.Draft || i.Status == SupplierInvoiceStatus.PendingApproval),
            cancellationToken);
}
