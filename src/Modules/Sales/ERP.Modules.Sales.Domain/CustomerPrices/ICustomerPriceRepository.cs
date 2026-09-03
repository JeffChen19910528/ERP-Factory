using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.CustomerPrices;

public interface ICustomerPriceRepository : IRepository<CustomerPrice, Guid>
{
    /// <summary>Every candidate CustomerPrice for a Customer/Product pair, Active or not - used by
    /// ICustomerPricingResolver to know which RuleDefinitionIds are even worth asking Rule Engine about,
    /// and by CustomerPricesController/administrators to see the full history for a pair.</summary>
    Task<IReadOnlyList<CustomerPrice>> GetByCustomerAndProductAsync(
        Guid customerId, Guid productId, CancellationToken cancellationToken = default);
}
