using ERP.SharedKernel.Exceptions;
using CustomerNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Services;

public static class CustomerNoteCompanyGuard
{
    public static void EnsureBelongsToCompany(this CustomerNoteAggregate note, Guid companyId)
    {
        if (note.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CustomerNote", note.Id);
        }
    }
}
