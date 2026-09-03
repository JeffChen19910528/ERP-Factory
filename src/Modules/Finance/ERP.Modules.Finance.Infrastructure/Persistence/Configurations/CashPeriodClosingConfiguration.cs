using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CashPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Cash.CashPeriodClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CashPeriodClosingConfiguration : IEntityTypeConfiguration<CashPeriodClosingAggregate>
{
    public void Configure(EntityTypeBuilder<CashPeriodClosingAggregate> builder)
    {
        builder.ToTable("CashPeriodClosing");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.CashAccountId).IsRequired();
        builder.Property(c => c.FiscalPeriodId).IsRequired();
        builder.Property(c => c.ClosingBalance).HasColumnType("decimal(18,4)").IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_CashPeriodClosing_TenantId");
        builder.HasIndex(c => c.CompanyId).HasDatabaseName("IX_CashPeriodClosing_CompanyId");
        builder.HasIndex(c => new { c.CompanyId, c.CashAccountId, c.FiscalPeriodId }).IsUnique()
            .HasDatabaseName("IX_CashPeriodClosing_CompanyId_CashAccountId_FiscalPeriodId");

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
