using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RfDeviceSessionAggregate = global::ERP.Modules.RfDevice.Domain.Sessions.RfDeviceSession;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Configurations;

public sealed class RfDeviceSessionConfiguration : IEntityTypeConfiguration<RfDeviceSessionAggregate>
{
    public void Configure(EntityTypeBuilder<RfDeviceSessionAggregate> builder)
    {
        builder.ToTable("RfDeviceSession");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.DeviceId).IsRequired();
        builder.Property(s => s.UserId).IsRequired();
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.StartedAt).IsRequired();
        builder.Property(s => s.EndedAt);
        builder.Property(s => s.LastHeartbeatAt).IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_RfDeviceSession_TenantId");
        builder.HasIndex(s => s.DeviceId).HasDatabaseName("IX_RfDeviceSession_DeviceId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_RfDeviceSession_Status");
    }
}
