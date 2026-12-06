using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using RfDeviceEntity = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;
using RfDeviceSessionEntity = global::ERP.Modules.RfDevice.Domain.Sessions.RfDeviceSession;
using RfScanCommandEntity = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence;

public sealed class RfDeviceDbContext(DbContextOptions<RfDeviceDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<RfDeviceEntity> RfDevices => Set<RfDeviceEntity>();

    public DbSet<RfDeviceSessionEntity> RfDeviceSessions => Set<RfDeviceSessionEntity>();

    public DbSet<RfScanCommandEntity> RfScanCommands => Set<RfScanCommandEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("rf_device");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RfDeviceDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
