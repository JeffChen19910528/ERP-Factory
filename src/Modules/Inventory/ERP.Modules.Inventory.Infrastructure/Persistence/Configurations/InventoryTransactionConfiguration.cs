using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InventoryTransactionEntity = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class InventoryTransactionConfiguration : IEntityTypeConfiguration<InventoryTransactionEntity>
{
    public void Configure(EntityTypeBuilder<InventoryTransactionEntity> builder)
    {
        builder.ToTable("InventoryTransaction");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.ProductId).IsRequired();
        builder.Property(t => t.WarehouseId).IsRequired();
        builder.Property(t => t.TransactionType).HasConversion<int>().IsRequired();
        builder.Property(t => t.Direction).HasConversion<int>().IsRequired();
        // Quantity mapped decimal(18,6) per database-standard.md, a new table following the written
        // standard exactly rather than copying StockItem's own pre-existing decimal(18,4) - same
        // "follow the standard, not the sibling" decision RFQ's own Quantity column already documents.
        builder.Property(t => t.Quantity).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(t => t.LotNumber).HasMaxLength(100);
        builder.Property(t => t.BatchNumber).HasMaxLength(100);
        // Comma-joined column - mirrors ReservationAllocation.SerialNumbers's own already-established
        // ValueConverter/ValueComparer pattern exactly (see Serial Number Management's own Architecture
        // Notes for why this is a plain business-key list, never a foreign key).
        builder.Property(t => t.SerialNumbers)
            .HasConversion(
                v => string.Join(',', v),
                v => string.IsNullOrEmpty(v) ? new List<string>() : v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                new ValueComparer<IReadOnlyCollection<string>>(
                    (a, b) => (a ?? new List<string>()).SequenceEqual(b ?? new List<string>()),
                    v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
                    v => v.ToList()))
            .HasColumnName("SerialNumbers")
            .HasMaxLength(2000);
        // Optional - see Inventory Costing's own "Inventory Transaction is the source of truth" rule.
        builder.Property(t => t.UnitCost).HasColumnType("decimal(18,6)");
        builder.Property(t => t.ExpirationDate);
        builder.Property(t => t.TransactionDate).IsRequired();
        builder.Property(t => t.ReferenceType).HasMaxLength(200).IsRequired();
        builder.Property(t => t.ReferenceId).IsRequired();
        builder.Property(t => t.Remark).HasMaxLength(1000);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_InventoryTransaction_TenantId");
        builder.HasIndex(t => t.CompanyId).HasDatabaseName("IX_InventoryTransaction_CompanyId");
        builder.HasIndex(t => t.ProductId).HasDatabaseName("IX_InventoryTransaction_ProductId");
        builder.HasIndex(t => t.WarehouseId).HasDatabaseName("IX_InventoryTransaction_WarehouseId");
        builder.HasIndex(t => t.TransactionType).HasDatabaseName("IX_InventoryTransaction_TransactionType");
        // Not unique - a legitimate future Adjustment could reference the same document as an already-
        // posted Receipt; idempotency is enforced in the Application layer's own existence check, not a
        // database constraint (see the spec's "Database Candidates" section).
        builder.HasIndex(t => new { t.ReferenceType, t.ReferenceId, t.ProductId, t.WarehouseId }).HasDatabaseName("IX_InventoryTransaction_Reference");

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
