using ERP.SharedKernel.Exceptions;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;

namespace ERP.Modules.Finance.Application.Vouchers.Services;

public static class VoucherCompanyGuard
{
    public static void EnsureBelongsToCompany(this VoucherAggregate voucher, Guid companyId)
    {
        if (voucher.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Voucher", voucher.Id);
        }
    }
}
