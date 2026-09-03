using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.RuleEngine.Infrastructure.Persistence.Configurations;

public sealed class RuleDefinitionConfiguration : IEntityTypeConfiguration<RuleDefinition>
{
    public void Configure(EntityTypeBuilder<RuleDefinition> builder)
    {
        builder.ToTable("RuleDefinition");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Category).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property(r => r.Priority).IsRequired();
        builder.Property(r => r.Version).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        // A Code can have many Versions, but each (Tenant, Code, Version) triple is unique;
        // "at most one Active version per Code" is an Application-layer invariant, not a DB constraint,
        // because Draft/Inactive/Archived versions of the same Code coexist by design.
        builder.HasIndex(r => new { r.TenantId, r.Code, r.Version }).IsUnique().HasDatabaseName("UX_RuleDefinition_Tenant_Code_Version");
        builder.HasIndex(r => new { r.TenantId, r.Category, r.Status }).HasDatabaseName("IX_RuleDefinition_Tenant_Category_Status");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Conditions, condition =>
        {
            condition.ToTable("RuleCondition");
            condition.WithOwner().HasForeignKey("RuleDefinitionId");
            condition.HasKey(c => c.Id);
            condition.Property(c => c.Field).HasMaxLength(100).IsRequired();
            condition.Property(c => c.Operator).HasConversion<int>().IsRequired();
            condition.Property(c => c.Value).HasMaxLength(500).IsRequired();
            condition.HasIndex("RuleDefinitionId").HasDatabaseName("IX_RuleCondition_RuleDefinitionId");
        });
        builder.Navigation(r => r.Conditions).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(r => r.Actions, action =>
        {
            action.ToTable("RuleAction");
            action.WithOwner().HasForeignKey("RuleDefinitionId");
            action.HasKey(a => a.Id);
            action.Property(a => a.ActionType).HasMaxLength(50).IsRequired();
            action.Property(a => a.TargetField).HasMaxLength(100).IsRequired();
            action.Property(a => a.Value).HasMaxLength(500).IsRequired();
            action.HasIndex("RuleDefinitionId").HasDatabaseName("IX_RuleAction_RuleDefinitionId");
        });
        builder.Navigation(r => r.Actions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
