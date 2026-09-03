using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Companies;

public interface ICompanyRepository : IRepository<Company, Guid>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);

    Task<bool> BusinessNumberExistsAsync(string businessNumber, CancellationToken cancellationToken = default);

    Task<bool> TaxNumberExistsAsync(string taxNumber, CancellationToken cancellationToken = default);
}
