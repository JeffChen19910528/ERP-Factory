using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.Infrastructure.Persistence.Configurations;

public sealed class RfScanCommandConfiguration : IEntityTypeConfiguration<RfScanCommandAggregate>
{
    public void Configure(EntityTypeBuilder<RfScanCommandAggregate> builder)
    {
        builder.ToTable("RfScanCommand");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.DeviceId).IsRequired();
        builder.Property(c => c.SessionId).IsRequired();
        builder.Property(c => c.ClientScanId).IsRequired();
        builder.Property(c => c.RawValue).HasMaxLength(2000).IsRequired();
        builder.Property(c => c.Symbology).HasConversion<int>().IsRequired();
        builder.Property(c => c.TargetEntityType).HasMaxLength(150);
        builder.Property(c => c.TargetEntityId);
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();
        builder.Property(c => c.FailureReason).HasMaxLength(1000);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_RfScanCommand_TenantId");
        builder.HasIndex(c => new { c.DeviceId, c.ClientScanId }).HasDatabaseName("IX_RfScanCommand_Device_ClientScanId");
        builder.HasIndex(c => c.SessionId).HasDatabaseName("IX_RfScanCommand_SessionId");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_RfScanCommand_Status");
        builder.HasIndex(c => c.TargetEntityId).HasDatabaseName("IX_RfScanCommand_TargetEntityId");

        builder.OwnsMany(c => c.ParsedFields, field =>
        {
            field.ToTable("RfScanCommandField");
            field.WithOwner().HasForeignKey("RfScanCommandId");
            field.HasKey(f => f.Id);
            field.Property(f => f.Key).HasMaxLength(100).IsRequired();
            field.Property(f => f.Value).HasMaxLength(1000).IsRequired();

            field.HasIndex("RfScanCommandId").HasDatabaseName("IX_RfScanCommandField_RfScanCommandId");
        });
        builder.Navigation(c => c.ParsedFields).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
