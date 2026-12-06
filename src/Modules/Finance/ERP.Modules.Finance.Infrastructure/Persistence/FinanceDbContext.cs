using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using AccountEntity = global::ERP.Modules.Finance.Domain.Accounts.Account;
using BudgetDefinitionEntity = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;
using BankAccountEntity = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using BankPeriodClosingEntity = global::ERP.Modules.Finance.Domain.Bank.BankPeriodClosing;
using BankReconciliationEntity = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;
using BankStatementEntity = global::ERP.Modules.Finance.Domain.Bank.BankStatement;
using BankTransactionEntity = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;
using CashAccountEntity = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashPeriodClosingEntity = global::ERP.Modules.Finance.Domain.Cash.CashPeriodClosing;
using CashReconciliationEntity = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;
using CashTransactionEntity = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using FiscalYearEntity = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using JournalEntryEntity = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using LedgerBalanceEntity = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;
using CustomerInvoiceEntity = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;
using CustomerNoteEntity = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;
using PostingRuleEntity = global::ERP.Modules.Finance.Domain.PostingRules.PostingRule;
using SupplierInvoiceEntity = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;
using SupplierNoteEntity = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;
using VoucherEntity = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;
using AssetCategoryEntity = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;
using FixedAssetEntity = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;
using DepreciationScheduleEntity = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using DepreciationRunEntity = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;
using PeriodClosingEntity = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;
using YearEndClosingEntity = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;
using RevaluationRunEntity = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;
using TaxAccountMappingEntity = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxPostingEntity = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxSettlementEntity = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Infrastructure.Persistence;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<AccountEntity> Accounts => Set<AccountEntity>();

    public DbSet<FiscalYearEntity> FiscalYears => Set<FiscalYearEntity>();

    public DbSet<PostingRuleEntity> PostingRules => Set<PostingRuleEntity>();

    public DbSet<JournalEntryEntity> JournalEntries => Set<JournalEntryEntity>();

    public DbSet<LedgerBalanceEntity> LedgerBalances => Set<LedgerBalanceEntity>();

    public DbSet<VoucherEntity> Vouchers => Set<VoucherEntity>();

    public DbSet<SupplierInvoiceEntity> SupplierInvoices => Set<SupplierInvoiceEntity>();

    public DbSet<SupplierNoteEntity> SupplierNotes => Set<SupplierNoteEntity>();

    public DbSet<CustomerInvoiceEntity> CustomerInvoices => Set<CustomerInvoiceEntity>();

    public DbSet<CustomerNoteEntity> CustomerNotes => Set<CustomerNoteEntity>();

    public DbSet<CashAccountEntity> CashAccounts => Set<CashAccountEntity>();

    public DbSet<CashTransactionEntity> CashTransactions => Set<CashTransactionEntity>();

    public DbSet<CashReconciliationEntity> CashReconciliations => Set<CashReconciliationEntity>();

    public DbSet<CashPeriodClosingEntity> CashPeriodClosings => Set<CashPeriodClosingEntity>();

    public DbSet<BankAccountEntity> BankAccounts => Set<BankAccountEntity>();

    public DbSet<BankTransactionEntity> BankTransactions => Set<BankTransactionEntity>();

    public DbSet<BankStatementEntity> BankStatements => Set<BankStatementEntity>();

    public DbSet<BankReconciliationEntity> BankReconciliations => Set<BankReconciliationEntity>();

    public DbSet<BankPeriodClosingEntity> BankPeriodClosings => Set<BankPeriodClosingEntity>();

    public DbSet<BudgetDefinitionEntity> BudgetDefinitions => Set<BudgetDefinitionEntity>();

    public DbSet<AssetCategoryEntity> AssetCategories => Set<AssetCategoryEntity>();

    public DbSet<FixedAssetEntity> FixedAssets => Set<FixedAssetEntity>();

    public DbSet<DepreciationScheduleEntity> DepreciationSchedules => Set<DepreciationScheduleEntity>();

    public DbSet<DepreciationRunEntity> DepreciationRuns => Set<DepreciationRunEntity>();

    public DbSet<PeriodClosingEntity> PeriodClosings => Set<PeriodClosingEntity>();

    public DbSet<YearEndClosingEntity> YearEndClosings => Set<YearEndClosingEntity>();

    public DbSet<RevaluationRunEntity> RevaluationRuns => Set<RevaluationRunEntity>();

    public DbSet<TaxAccountMappingEntity> TaxAccountMappings => Set<TaxAccountMappingEntity>();

    public DbSet<TaxPostingEntity> TaxPostings => Set<TaxPostingEntity>();

    public DbSet<TaxSettlementEntity> TaxSettlements => Set<TaxSettlementEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("finance");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinanceDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
