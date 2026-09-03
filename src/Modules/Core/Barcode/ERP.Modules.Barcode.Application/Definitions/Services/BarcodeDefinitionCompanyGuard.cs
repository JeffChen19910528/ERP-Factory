using ERP.Modules.Barcode.Domain.Definitions;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Application.Definitions.Services;

public static class BarcodeDefinitionCompanyGuard
{
    public static void EnsureBelongsToCompany(this BarcodeDefinition definition, Guid companyId)
    {
        if (definition.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BarcodeDefinition", definition.Id);
        }
    }
}
