using ERP.SharedKernel.Exceptions;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;

namespace ERP.Modules.Finance.Application.AccountsPayable.Services;

public static class SupplierInvoiceCompanyGuard
{
    public static void EnsureBelongsToCompany(this SupplierInvoiceAggregate invoice, Guid companyId)
    {
        if (invoice.CompanyId != companyId)
        {
            throw new EntityNotFoundException("SupplierInvoice", invoice.Id);
        }
    }
}
