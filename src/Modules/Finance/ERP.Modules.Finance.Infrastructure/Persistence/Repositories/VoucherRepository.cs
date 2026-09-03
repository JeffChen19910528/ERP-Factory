using Microsoft.EntityFrameworkCore;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;
using VoucherStatus = global::ERP.Modules.Finance.Domain.Vouchers.VoucherStatus;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class VoucherRepository(FinanceDbContext dbContext) : EfRepository<VoucherAggregate, Guid>(dbContext), IVoucherRepository
{
    public async override Task<VoucherAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Vouchers.Include(v => v.Lines).FirstOrDefaultAsync(v => v.Id == id, cancellationToken);

    public async Task<VoucherAggregate?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.Vouchers.Include(v => v.Lines).FirstOrDefaultAsync(v => v.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<bool> ExistsWithNumberInCompanyAsync(
        Guid companyId, string voucherNumber, Guid? excludeVoucherId = null, CancellationToken cancellationToken = default) =>
        await dbContext.Vouchers.AnyAsync(
            v => v.CompanyId == companyId && v.VoucherNumber == voucherNumber && (excludeVoucherId == null || v.Id != excludeVoucherId),
            cancellationToken);

    public async Task<int> CountOutstandingByPeriodAsync(Guid companyId, Guid fiscalPeriodId, CancellationToken cancellationToken = default) =>
        await dbContext.Vouchers.CountAsync(
            v => v.CompanyId == companyId && v.FiscalPeriodId == fiscalPeriodId
                && (v.Status == VoucherStatus.Draft || v.Status == VoucherStatus.PendingApproval),
            cancellationToken);
}
