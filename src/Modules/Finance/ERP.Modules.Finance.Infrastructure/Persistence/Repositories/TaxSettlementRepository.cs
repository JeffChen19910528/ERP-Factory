using ERP.BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using TaxSettlementAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Repositories;

public sealed class TaxSettlementRepository(FinanceDbContext dbContext)
    : EfRepository<TaxSettlementAggregate, Guid>(dbContext), ITaxSettlementRepository
{
    public async Task<bool> ExistsWithNumberInCompanyAsync(Guid companyId, string settlementNumber, CancellationToken cancellationToken = default) =>
        await dbContext.TaxSettlements.AnyAsync(s => s.CompanyId == companyId && s.SettlementNumber == settlementNumber, cancellationToken);

    public async Task<TaxSettlementAggregate?> GetLatestByPeriodAndProfileAsync(
        Guid companyId, Guid fiscalPeriodId, Guid taxProfileId, CancellationToken cancellationToken = default) =>
        await dbContext.TaxSettlements
            .Where(s => s.CompanyId == companyId && s.FiscalPeriodId == fiscalPeriodId && s.TaxProfileId == taxProfileId)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
