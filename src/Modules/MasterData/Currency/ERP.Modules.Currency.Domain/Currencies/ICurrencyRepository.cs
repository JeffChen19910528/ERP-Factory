using ERP.SharedKernel.Domain;

namespace ERP.Modules.Currency.Domain.Currencies;

public interface ICurrencyRepository : IRepository<Currency, Guid>
{
    Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);
}
