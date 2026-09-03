using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Application.Templates.Services;

public static class BarcodeTemplateCompanyGuard
{
    public static void EnsureBelongsToCompany(this BarcodeTemplate template, Guid companyId)
    {
        if (template.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BarcodeTemplate", template.Id);
        }
    }
}
