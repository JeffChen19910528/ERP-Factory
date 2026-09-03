using ERP.SharedKernel.Exceptions;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;

namespace ERP.Modules.Finance.Application.Accounts.Services;

/// <summary>Fail-secure company-isolation guard - throws EntityNotFoundException (never Forbidden), applied
/// from this feature's first line of code, mirroring every prior module's own CompanyGuard (e.g. Bin's).</summary>
public static class AccountCompanyGuard
{
    public static void EnsureBelongsToCompany(this AccountAggregate account, Guid companyId)
    {
        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Account", account.Id);
        }
    }
}
