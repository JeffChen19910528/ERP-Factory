using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

/// <summary>
/// BudgetDefinition owns BudgetVersion, which in turn owns BudgetLine - a two-level owned-collection nest,
/// the natural extension of Voucher's own single-level header/owned-lines shape
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules 1-3). The composite
/// (BudgetDefinitionId, VersionNumber) index is included from this sprint's own migration so an unbounded
/// Frozen-then-Revise cycle depth stays cheap to query regardless of how many superseded Versions a
/// Definition accumulates over the years (Risk).
/// </summary>
public sealed class BudgetDefinitionConfiguration : IEntityTypeConfiguration<BudgetDefinitionAggregate>
{
    private const string DecimalColumnType = "decimal(18,4)";
    private const int NameMaxLength = 200;
    private const int DescriptionMaxLength = 1000;
    private const int RejectionReasonMaxLength = 1000;
    private const int CostCenterMaxLength = 100;
    private const int ProjectMaxLength = 100;

    public void Configure(EntityTypeBuilder<BudgetDefinitionAggregate> builder)
    {
        builder.ToTable("BudgetDefinition");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.CompanyId).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(NameMaxLength).IsRequired();
        builder.Property(d => d.FiscalYearId).IsRequired();
        builder.Property(d => d.Scenario).HasConversion<int>().IsRequired();
        builder.Property(d => d.Status).HasConversion<int>().IsRequired();
        builder.Property(d => d.Description).HasMaxLength(DescriptionMaxLength);
        builder.Property(d => d.WorkflowInstanceId);
        builder.Property(d => d.RejectionReason).HasMaxLength(RejectionReasonMaxLength);

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(d => d.TenantId).HasDatabaseName("IX_BudgetDefinition_TenantId");
        builder.HasIndex(d => d.CompanyId).HasDatabaseName("IX_BudgetDefinition_CompanyId");
        builder.HasIndex(d => d.FiscalYearId).HasDatabaseName("IX_BudgetDefinition_FiscalYearId");
        builder.HasIndex(d => d.Status).HasDatabaseName("IX_BudgetDefinition_Status");
        builder.HasIndex(d => d.WorkflowInstanceId).HasDatabaseName("IX_BudgetDefinition_WorkflowInstanceId");
        builder.HasIndex(d => new { d.CompanyId, d.FiscalYearId, d.Name })
            .IsUnique()
            .HasDatabaseName("IX_BudgetDefinition_CompanyId_FiscalYearId_Name");

        builder.HasQueryFilter(d => d.DeletedAt == null);

        builder.OwnsMany(d => d.Versions, version =>
        {
            version.ToTable("BudgetVersion");
            version.WithOwner().HasForeignKey("BudgetDefinitionId");
            version.HasKey(v => v.Id);

            // Client-assigned, never store-generated: a BudgetVersion/BudgetLine is constructed with its own
            // Guid already set. Without this, EF's default ValueGeneratedOnAdd makes "the key is already
            // populated" mean "this row already exists", so a child appended to an aggregate that is already
            // being tracked is painted Modified and EF emits an UPDATE against a row that was never inserted.
            // Voucher never hits this because its Lines only ever exist at Create time, when the entire graph
            // is Added together; Budget is the first aggregate here to grow children after Create.
            version.Property(v => v.Id).ValueGeneratedNever();

            version.Property(v => v.VersionNumber).IsRequired();
            version.Property(v => v.Status).HasConversion<int>().IsRequired();
            version.Property(v => v.IsCurrent).IsRequired();
            version.Property(v => v.CreatedFromVersionId);
            version.Property(v => v.RowVersion).IsRowVersion().IsRequired(false);

            version.HasIndex("BudgetDefinitionId").HasDatabaseName("IX_BudgetVersion_BudgetDefinitionId");
            version.HasIndex("BudgetDefinitionId", nameof(Domain.Budget.BudgetVersion.VersionNumber))
                .HasDatabaseName("IX_BudgetVersion_BudgetDefinitionId_VersionNumber");
            version.HasIndex(v => v.IsCurrent).HasDatabaseName("IX_BudgetVersion_IsCurrent");

            version.OwnsMany(v => v.Lines, line =>
            {
                line.ToTable("BudgetLine");
                line.WithOwner().HasForeignKey("BudgetVersionId");
                line.HasKey(l => l.Id);
                line.Property(l => l.Id).ValueGeneratedNever();

                line.Property(l => l.AccountId).IsRequired();
                line.Property(l => l.FiscalPeriodId).IsRequired();
                line.Property(l => l.DepartmentId);
                line.Property(l => l.CostCenter).HasMaxLength(CostCenterMaxLength);
                line.Property(l => l.Project).HasMaxLength(ProjectMaxLength);
                line.Property(l => l.CurrencyId);
                line.Property(l => l.Amount).HasColumnType(DecimalColumnType).IsRequired();
                line.Property(l => l.Category).HasConversion<int>().IsRequired();

                line.HasIndex("BudgetVersionId").HasDatabaseName("IX_BudgetLine_BudgetVersionId");
                line.HasIndex(l => l.AccountId).HasDatabaseName("IX_BudgetLine_AccountId");
                line.HasIndex(l => l.FiscalPeriodId).HasDatabaseName("IX_BudgetLine_FiscalPeriodId");
                line.HasIndex(l => l.DepartmentId).HasDatabaseName("IX_BudgetLine_DepartmentId");
                line.HasIndex(l => new { l.AccountId, l.FiscalPeriodId }).HasDatabaseName("IX_BudgetLine_AccountId_FiscalPeriodId");
            });
            version.Navigation(v => v.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(d => d.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
