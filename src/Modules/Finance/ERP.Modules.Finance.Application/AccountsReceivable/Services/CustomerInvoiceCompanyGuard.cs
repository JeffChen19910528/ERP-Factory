using ERP.SharedKernel.Exceptions;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Services;

public static class CustomerInvoiceCompanyGuard
{
    public static void EnsureBelongsToCompany(this CustomerInvoiceAggregate invoice, Guid companyId)
    {
        if (invoice.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CustomerInvoice", invoice.Id);
        }
    }
}
