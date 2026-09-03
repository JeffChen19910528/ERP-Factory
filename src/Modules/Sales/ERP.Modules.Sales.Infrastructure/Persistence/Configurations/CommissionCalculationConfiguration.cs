using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CommissionCalculationEntity = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class CommissionCalculationConfiguration : IEntityTypeConfiguration<CommissionCalculationEntity>
{
    public void Configure(EntityTypeBuilder<CommissionCalculationEntity> builder)
    {
        builder.ToTable("CommissionCalculation");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.SalesOrderId).IsRequired();
        builder.Property(c => c.SalespersonId).IsRequired();
        builder.Property(c => c.CommissionPlanId).IsRequired();
        builder.Property(c => c.OrderTotal).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(c => c.ComputedAmount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();
        builder.Property(c => c.RejectionReason).HasMaxLength(1000);
        builder.Property(c => c.VoidReason).HasMaxLength(1000);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_CommissionCalculation_TenantId");
        builder.HasIndex(c => c.SalesOrderId).IsUnique().HasDatabaseName("IX_CommissionCalculation_SalesOrderId");
        builder.HasIndex(c => c.SalespersonId).HasDatabaseName("IX_CommissionCalculation_SalespersonId");
        builder.HasIndex(c => c.CommissionPlanId).HasDatabaseName("IX_CommissionCalculation_CommissionPlanId");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_CommissionCalculation_Status");

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
