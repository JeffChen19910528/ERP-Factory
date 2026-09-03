using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class FiscalYearConfiguration : IEntityTypeConfiguration<FiscalYearAggregate>
{
    public void Configure(EntityTypeBuilder<FiscalYearAggregate> builder)
    {
        builder.ToTable("FiscalYear");
        builder.HasKey(y => y.Id);

        builder.Property(y => y.TenantId).IsRequired();
        builder.Property(y => y.CompanyId).IsRequired();
        builder.Property(y => y.Code).HasMaxLength(50).IsRequired();
        builder.Property(y => y.StartDate).IsRequired();
        builder.Property(y => y.EndDate).IsRequired();
        builder.Property(y => y.Status).HasConversion<int>().IsRequired();

        builder.Property(y => y.CreatedAt).IsRequired();
        builder.Property(y => y.CreatedBy).IsRequired();
        builder.Property(y => y.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(y => new { y.CompanyId, y.Code }).IsUnique().HasDatabaseName("UX_FiscalYear_Company_Code");
        builder.HasIndex(y => y.TenantId).HasDatabaseName("IX_FiscalYear_TenantId");
        builder.HasIndex(y => y.CompanyId).HasDatabaseName("IX_FiscalYear_CompanyId");

        builder.HasQueryFilter(y => y.DeletedAt == null);

        builder.OwnsMany(y => y.Periods, period =>
        {
            period.ToTable("FiscalPeriod");
            period.WithOwner().HasForeignKey("FiscalYearId");
            period.HasKey(p => p.Id);

            period.Property(p => p.PeriodNumber).IsRequired();
            period.Property(p => p.StartDate).IsRequired();
            period.Property(p => p.EndDate).IsRequired();
            period.Property(p => p.Status).HasConversion<int>().IsRequired();

            period.HasIndex("FiscalYearId").HasDatabaseName("IX_FiscalPeriod_FiscalYearId");
            period.HasIndex(p => p.Status).HasDatabaseName("IX_FiscalPeriod_Status");
            period.HasIndex(p => p.StartDate).HasDatabaseName("IX_FiscalPeriod_StartDate");
        });
        builder.Navigation(y => y.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
