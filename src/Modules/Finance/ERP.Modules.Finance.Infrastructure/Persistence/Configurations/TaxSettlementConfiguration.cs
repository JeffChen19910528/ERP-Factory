using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxSettlementAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class TaxSettlementConfiguration : IEntityTypeConfiguration<TaxSettlementAggregate>
{
    public void Configure(EntityTypeBuilder<TaxSettlementAggregate> builder)
    {
        builder.ToTable("TaxSettlement");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.SettlementNumber).HasMaxLength(50).IsRequired();
        builder.Property(s => s.FiscalPeriodId).IsRequired();
        builder.Property(s => s.TaxProfileId).IsRequired();
        builder.Property(s => s.SettlementDate).IsRequired();
        builder.Property(s => s.TotalInputTax).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.TotalOutputTax).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.ClearingAccountId).IsRequired();
        builder.Property(s => s.IncludedTaxPostingIdsCsv).HasMaxLength(4000);
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.VoucherId);
        builder.Property(s => s.ReversalVoucherId);
        builder.Property(s => s.ReversalReason).HasMaxLength(1000);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.Ignore(s => s.NetAmount);
        builder.Ignore(s => s.IncludedTaxPostingIds);

        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_TaxSettlement_TenantId");
        builder.HasIndex(s => s.CompanyId).HasDatabaseName("IX_TaxSettlement_CompanyId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_TaxSettlement_Status");
        builder.HasIndex(s => s.FiscalPeriodId).HasDatabaseName("IX_TaxSettlement_FiscalPeriodId");
        builder.HasIndex(s => new { s.CompanyId, s.SettlementNumber }).IsUnique().HasDatabaseName("IX_TaxSettlement_CompanyId_SettlementNumber");

        builder.HasQueryFilter(s => s.DeletedAt == null);
    }
}
