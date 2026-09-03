using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Configurations;

public sealed class RfDeviceConfiguration : IEntityTypeConfiguration<RfDeviceAggregate>
{
    public void Configure(EntityTypeBuilder<RfDeviceAggregate> builder)
    {
        builder.ToTable("RfDevice");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.CompanyId).IsRequired();
        builder.Property(d => d.DeviceCode).HasMaxLength(50).IsRequired();
        builder.Property(d => d.DeviceType).HasConversion<int>().IsRequired();
        builder.Property(d => d.Status).HasConversion<int>().IsRequired();
        builder.Property(d => d.SerialNumber).HasMaxLength(100);
        builder.Property(d => d.Remark).HasMaxLength(1000);
        builder.Property(d => d.AssignedToUserId);
        builder.Property(d => d.AssignedToWarehouseId);

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(d => d.TenantId).HasDatabaseName("IX_RfDevice_TenantId");
        builder.HasIndex(d => new { d.CompanyId, d.DeviceCode }).IsUnique().HasDatabaseName("UX_RfDevice_Company_DeviceCode");
        builder.HasIndex(d => d.Status).HasDatabaseName("IX_RfDevice_Status");
        builder.HasIndex(d => d.AssignedToUserId).HasDatabaseName("IX_RfDevice_AssignedToUserId");
        builder.HasIndex(d => d.AssignedToWarehouseId).HasDatabaseName("IX_RfDevice_AssignedToWarehouseId");
    }
}
