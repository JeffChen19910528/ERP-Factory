using Microsoft.EntityFrameworkCore;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class WaveRepository(WarehouseManagementDbContext dbContext) : EfRepository<WaveAggregate, Guid>(dbContext), IWaveRepository
{
    public async override Task<WaveAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.Waves.Include(w => w.Lines).FirstOrDefaultAsync(w => w.Id == id, cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> GetActiveMemberPickListIdsAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Waves
            .Include(w => w.Lines)
            .Where(w => w.CompanyId == companyId && (w.Status == WaveStatus.Draft || w.Status == WaveStatus.Released))
            .SelectMany(w => w.Lines.Select(l => l.PickListId))
            .ToListAsync(cancellationToken);

    public async Task<WaveAggregate?> GetByMemberPickListIdAsync(Guid pickListId, CancellationToken cancellationToken = default) =>
        await dbContext.Waves.Include(w => w.Lines).FirstOrDefaultAsync(w => w.Lines.Any(l => l.PickListId == pickListId), cancellationToken);

}
