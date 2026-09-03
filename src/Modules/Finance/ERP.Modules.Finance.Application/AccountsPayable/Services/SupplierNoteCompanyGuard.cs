using ERP.SharedKernel.Exceptions;
using SupplierNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;

namespace ERP.Modules.Finance.Application.AccountsPayable.Services;

public static class SupplierNoteCompanyGuard
{
    public static void EnsureBelongsToCompany(this SupplierNoteAggregate note, Guid companyId)
    {
        if (note.CompanyId != companyId)
        {
            throw new EntityNotFoundException("SupplierNote", note.Id);
        }
    }
}
