using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;

namespace ERP.Modules.Notification.Infrastructure.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<NotificationEntity>
{
    public void Configure(EntityTypeBuilder<NotificationEntity> builder)
    {
        builder.ToTable("Notification");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.TenantId).IsRequired();
        builder.Property(n => n.Recipient).HasMaxLength(320).IsRequired();
        builder.Property(n => n.Channel).HasConversion<int>().IsRequired();
        builder.Property(n => n.Subject).HasMaxLength(500);
        builder.Property(n => n.Body).HasMaxLength(4000).IsRequired();
        builder.Property(n => n.Status).HasConversion<int>().IsRequired();
        builder.Property(n => n.Attempts).IsRequired();
        builder.Property(n => n.LastError).HasMaxLength(2000);

        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.CreatedBy).IsRequired();
        builder.Property(n => n.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(n => n.Status).HasDatabaseName("IX_Notification_Status");
        builder.HasIndex(n => n.TenantId).HasDatabaseName("IX_Notification_TenantId");

        builder.HasQueryFilter(n => n.DeletedAt == null);
    }
}
