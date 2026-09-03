using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PostingRuleAggregate = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class PostingRuleConfiguration : IEntityTypeConfiguration<PostingRuleAggregate>
{
    public void Configure(EntityTypeBuilder<PostingRuleAggregate> builder)
    {
        builder.ToTable("PostingRule");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.EventType).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Direction).HasMaxLength(50);
        builder.Property(r => r.DebitAccountId).IsRequired();
        builder.Property(r => r.CreditAccountId).IsRequired();
        builder.Property(r => r.IsActive).IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_PostingRule_TenantId");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_PostingRule_CompanyId");
        builder.HasIndex(r => new { r.CompanyId, r.EventType, r.Direction, r.IsActive }).HasDatabaseName("IX_PostingRule_Company_Event_Direction_Active");

        builder.HasQueryFilter(r => r.DeletedAt == null);
    }
}
