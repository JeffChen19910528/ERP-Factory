using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class FixedAssetConfiguration : IEntityTypeConfiguration<FixedAssetAggregate>
{
    public void Configure(EntityTypeBuilder<FixedAssetAggregate> builder)
    {
        builder.ToTable("FixedAsset");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.AssetNumber).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AssetName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.AssetCategoryId).IsRequired();
        builder.Property(a => a.AcquisitionDate);
        builder.Property(a => a.AcquisitionCost).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(a => a.AdditionalCost).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(a => a.CapitalizedCostAsPosted).HasColumnType("decimal(18,4)");
        builder.Property(a => a.SupplierId);
        builder.Property(a => a.SupplierInvoiceId);
        builder.Property(a => a.WarehouseLocationId);
        builder.Property(a => a.LocationDescription).HasMaxLength(500);
        builder.Property(a => a.DepartmentId);
        builder.Property(a => a.CustodianName).HasMaxLength(200);
        builder.Property(a => a.CurrencyId);
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();
        builder.Property(a => a.WorkflowInstanceId);
        builder.Property(a => a.CapitalizationVoucherId);
        builder.Property(a => a.DisposalVoucherId);
        builder.Property(a => a.DisposalDate);
        builder.Property(a => a.DisposalProceeds).HasColumnType("decimal(18,4)");
        builder.Property(a => a.DisposalReason).HasMaxLength(1000);
        builder.Property(a => a.RetirementDate);
        builder.Property(a => a.RetirementReason).HasMaxLength(1000);
        builder.Property(a => a.Remark).HasMaxLength(1000);

        builder.Property(a => a.PendingDisposalKind).HasConversion<int?>();
        builder.Property(a => a.PendingDisposalProceeds).HasColumnType("decimal(18,4)");
        builder.Property(a => a.PendingDisposalReason).HasMaxLength(1000);
        builder.Property(a => a.PendingFiscalPeriodId);
        builder.Property(a => a.PendingPostingDate);
        builder.Property(a => a.PendingOffsetAccountId);
        builder.Property(a => a.PendingGainLossAccountId);

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_FixedAsset_TenantId");
        builder.HasIndex(a => a.CompanyId).HasDatabaseName("IX_FixedAsset_CompanyId");
        builder.HasIndex(a => a.AssetCategoryId).HasDatabaseName("IX_FixedAsset_AssetCategoryId");
        builder.HasIndex(a => a.Status).HasDatabaseName("IX_FixedAsset_Status");
        builder.HasIndex(a => a.DepartmentId).HasDatabaseName("IX_FixedAsset_DepartmentId");
        builder.HasIndex(a => a.WorkflowInstanceId).HasDatabaseName("IX_FixedAsset_WorkflowInstanceId");
        builder.HasIndex(a => new { a.CompanyId, a.AssetNumber }).IsUnique().HasDatabaseName("IX_FixedAsset_CompanyId_AssetNumber");

        builder.HasQueryFilter(a => a.DeletedAt == null);

        builder.OwnsMany(a => a.TransferHistory, history =>
        {
            history.ToTable("AssetTransferHistory");
            history.WithOwner().HasForeignKey("FixedAssetId");
            history.HasKey(h => h.Id);
            history.Property(h => h.Id).ValueGeneratedNever();

            history.Property(h => h.TransferDate).IsRequired();
            history.Property(h => h.FromLocation).HasMaxLength(500);
            history.Property(h => h.ToLocation).HasMaxLength(500);
            history.Property(h => h.FromDepartmentId);
            history.Property(h => h.ToDepartmentId);
            history.Property(h => h.FromCustodianName).HasMaxLength(200);
            history.Property(h => h.ToCustodianName).HasMaxLength(200);
            history.Property(h => h.Reason).HasMaxLength(1000);
            history.Property(h => h.PerformedByUserId).IsRequired();

            history.HasIndex("FixedAssetId").HasDatabaseName("IX_AssetTransferHistory_FixedAssetId");
        });
        builder.Navigation(a => a.TransferHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(a => a.ValuationHistory, history =>
        {
            history.ToTable("AssetValuationHistory");
            history.WithOwner().HasForeignKey("FixedAssetId");
            history.HasKey(h => h.Id);
            history.Property(h => h.Id).ValueGeneratedNever();

            history.Property(h => h.ValuationDate).IsRequired();
            history.Property(h => h.PreviousValue).HasColumnType("decimal(18,4)").IsRequired();
            history.Property(h => h.NewValue).HasColumnType("decimal(18,4)").IsRequired();
            history.Property(h => h.RevaluationReason).HasMaxLength(1000);
            history.Property(h => h.AppraisedBy).HasMaxLength(200);
            history.Property(h => h.PerformedByUserId).IsRequired();

            history.HasIndex("FixedAssetId").HasDatabaseName("IX_AssetValuationHistory_FixedAssetId");
        });
        builder.Navigation(a => a.ValuationHistory).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(a => a.StatusHistory, history =>
        {
            history.ToTable("AssetStatusHistory");
            history.WithOwner().HasForeignKey("FixedAssetId");
            history.HasKey(h => h.Id);
            history.Property(h => h.Id).ValueGeneratedNever();

            history.Property(h => h.FromStatus).HasConversion<int>().IsRequired();
            history.Property(h => h.ToStatus).HasConversion<int>().IsRequired();
            history.Property(h => h.ChangedAtUtc).IsRequired();
            history.Property(h => h.ChangedByUserId).IsRequired();
            history.Property(h => h.Reason).HasMaxLength(1000);

            history.HasIndex("FixedAssetId").HasDatabaseName("IX_AssetStatusHistory_FixedAssetId");
        });
        builder.Navigation(a => a.StatusHistory).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
