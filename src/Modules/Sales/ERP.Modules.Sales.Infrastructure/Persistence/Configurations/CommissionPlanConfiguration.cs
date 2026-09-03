using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CommissionPlanEntity = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class CommissionPlanConfiguration : IEntityTypeConfiguration<CommissionPlanEntity>
{
    public void Configure(EntityTypeBuilder<CommissionPlanEntity> builder)
    {
        builder.ToTable("CommissionPlan");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.SalespersonId);
        builder.Property(p => p.SalespersonCategory).HasMaxLength(100);
        builder.Property(p => p.EffectiveFrom).IsRequired();
        builder.Property(p => p.EffectiveTo);
        builder.Property(p => p.Priority).IsRequired();
        builder.Property(p => p.TiersCsv).HasColumnName("TiersCsv").HasMaxLength(4000).IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.Version).IsRequired();
        builder.Property(p => p.PreviousVersionId);
        builder.Property(p => p.RuleDefinitionId);

        // Tiers is a computed, CSV-backed read-only projection (not its own column) - see
        // CommissionPlan.cs's own doc comment on TiersCsv for the rationale.
        builder.Ignore(p => p.Tiers);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_CommissionPlan_TenantId");
        builder.HasIndex(p => p.Code).HasDatabaseName("IX_CommissionPlan_Code");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_CommissionPlan_Status");
        builder.HasIndex(p => p.SalespersonId).HasDatabaseName("IX_CommissionPlan_SalespersonId");
        builder.HasIndex(p => p.RuleDefinitionId).HasDatabaseName("IX_CommissionPlan_RuleDefinitionId");
        builder.HasIndex(p => p.PreviousVersionId).HasDatabaseName("IX_CommissionPlan_PreviousVersionId");

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
