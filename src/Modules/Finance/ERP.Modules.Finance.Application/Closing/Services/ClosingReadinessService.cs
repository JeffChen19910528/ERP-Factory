using ClosingChecklistItemType = global::ERP.Modules.Finance.Domain.Closing.ClosingChecklistItemType;
using ClosingChecklistResult = global::ERP.Modules.Finance.Domain.Closing.ClosingChecklistResult;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.Application.Closing.Services;

/// <summary>A single (ItemType, Result, Detail) checklist row - the shape both CreatePeriodClosingCommand
/// (persisted as a PeriodClosing's own owned ClosingChecklistItem) and RunClosingReadinessQuery (a read-only
/// preview, never persisted) consume (docs/specifications/usecases/finance/FinancialClosing.md, Closing
/// Checklist).</summary>
public sealed record ClosingChecklistItemResult(ClosingChecklistItemType ItemType, ClosingChecklistResult Result, string Detail);

/// <summary>Computes the fixed, documented Closing Checklist (docs/specifications/usecases/finance/
/// FinancialClosing.md, "Closing Checklist - a fixed, documented set") against every already-shipped Finance
/// capability's own same-module repository - never a new, independently-configurable rule engine. Read-only:
/// this service never mutates anything, so it is equally safe to call from a read-only preview
/// (RunClosingReadinessQuery) or immediately before persisting a Draft PeriodClosing
/// (CreatePeriodClosingCommand).</summary>
public sealed class ClosingReadinessService(
    IJournalEntryRepository journalEntryRepository, IVoucherRepository voucherRepository,
    ISupplierInvoiceRepository supplierInvoiceRepository, ICustomerInvoiceRepository customerInvoiceRepository,
    ICashPeriodClosingRepository cashPeriodClosingRepository, ICashAccountRepository cashAccountRepository,
    IBankPeriodClosingRepository bankPeriodClosingRepository, IBankAccountRepository bankAccountRepository,
    IDepreciationRunRepository depreciationRunRepository, IDepreciationScheduleRepository depreciationScheduleRepository,
    IFixedAssetRepository fixedAssetRepository)
{
    public async Task<IReadOnlyList<ClosingChecklistItemResult>> RunPeriodChecklistAsync(
        Guid companyId, Guid fiscalPeriodId, DateOnly fiscalPeriodEndDate, CancellationToken cancellationToken)
    {
        var items = new List<ClosingChecklistItemResult>();

        var hasDraftJournalEntries = await journalEntryRepository.HasDraftEntryForPeriodsAsync(companyId, [fiscalPeriodId], cancellationToken);
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoDraftJournalEntries,
            hasDraftJournalEntries ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            hasDraftJournalEntries
                ? "One or more Draft Journal Entries reference this Fiscal Period."
                : "No Draft Journal Entries reference this Fiscal Period."));

        var outstandingVouchers = await voucherRepository.CountOutstandingByPeriodAsync(companyId, fiscalPeriodId, cancellationToken);
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoDraftOrPendingVouchers,
            outstandingVouchers > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            outstandingVouchers > 0
                ? $"{outstandingVouchers} Draft/PendingApproval Voucher(s) reference this Fiscal Period."
                : "No Draft/PendingApproval Vouchers reference this Fiscal Period."));

        var pendingSupplierInvoices = await supplierInvoiceRepository.CountPendingByPeriodAsync(companyId, fiscalPeriodId, cancellationToken);
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoPendingSupplierInvoices,
            pendingSupplierInvoices > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            pendingSupplierInvoices > 0
                ? $"{pendingSupplierInvoices} Draft/PendingApproval Supplier Invoice(s) reference this Fiscal Period."
                : "No Draft/PendingApproval Supplier Invoices reference this Fiscal Period."));

        var pendingCustomerInvoices = await customerInvoiceRepository.CountPendingByPeriodAsync(companyId, fiscalPeriodId, cancellationToken);
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoPendingCustomerInvoices,
            pendingCustomerInvoices > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            pendingCustomerInvoices > 0
                ? $"{pendingCustomerInvoices} Draft/PendingApproval Customer Invoice(s) reference this Fiscal Period."
                : "No Draft/PendingApproval Customer Invoices reference this Fiscal Period."));

        var activeCashAccounts = await cashAccountRepository.GetAllActiveByCompanyAsync(companyId, cancellationToken);
        var cashAccountsMissingClosing = 0;
        foreach (var cashAccount in activeCashAccounts)
        {
            if (!await cashPeriodClosingRepository.ExistsAsync(companyId, cashAccount.Id, fiscalPeriodId, cancellationToken))
            {
                cashAccountsMissingClosing++;
            }
        }

        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.CashPeriodClosingComplete,
            cashAccountsMissingClosing > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            cashAccountsMissingClosing > 0
                ? $"{cashAccountsMissingClosing} Active Cash Account(s) have no CashPeriodClosing row for this Fiscal Period."
                : "Every Active Cash Account has a CashPeriodClosing row for this Fiscal Period."));

        var activeBankAccounts = await bankAccountRepository.GetAllActiveByCompanyAsync(companyId, cancellationToken);
        var bankAccountsMissingClosing = 0;
        foreach (var bankAccount in activeBankAccounts)
        {
            if (!await bankPeriodClosingRepository.ExistsAsync(companyId, bankAccount.Id, fiscalPeriodId, cancellationToken))
            {
                bankAccountsMissingClosing++;
            }
        }

        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.BankPeriodClosingComplete,
            bankAccountsMissingClosing > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            bankAccountsMissingClosing > 0
                ? $"{bankAccountsMissingClosing} Active Bank Account(s) have no BankPeriodClosing row for this Fiscal Period."
                : "Every Active Bank Account has a BankPeriodClosing row for this Fiscal Period."));

        var pendingDepreciationRuns = await depreciationRunRepository.CountPendingByPeriodAsync(companyId, fiscalPeriodId, cancellationToken);
        var depreciationDueButNotRun = await depreciationScheduleRepository.HasDepreciationDueForPeriodAsync(
            companyId, fiscalPeriodId, fiscalPeriodEndDate, cancellationToken);
        var depreciationFailed = pendingDepreciationRuns > 0 || depreciationDueButNotRun;
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoPendingDepreciationRuns,
            depreciationFailed ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            depreciationFailed
                ? $"{pendingDepreciationRuns} Draft/PendingApproval Depreciation Run(s) and/or depreciation due but not yet run reference this Fiscal Period."
                : "No pending Depreciation Runs and no depreciation due but not yet run for this Fiscal Period."));

        var pendingFixedAssetTransactions = await fixedAssetRepository.CountPendingTransactionsByPeriodAsync(companyId, fiscalPeriodId, cancellationToken);
        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.NoPendingFixedAssetTransactions,
            pendingFixedAssetTransactions > 0 ? ClosingChecklistResult.Failed : ClosingChecklistResult.Passed,
            pendingFixedAssetTransactions > 0
                ? $"{pendingFixedAssetTransactions} Fixed Asset(s) have an outstanding Capitalization/Disposal staged into this Fiscal Period."
                : "No Fixed Asset has an outstanding Capitalization/Disposal staged into this Fiscal Period."));

        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.ExchangeDifferencePosted, ClosingChecklistResult.NotApplicable,
            "Exchange Difference is a separate, not-yet-built Phase 7 feature."));

        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.TaxPostingComplete, ClosingChecklistResult.NotApplicable,
            "Tax Posting is a separate, not-yet-built Phase 7 feature."));

        items.Add(new ClosingChecklistItemResult(
            ClosingChecklistItemType.RequiredAdjustmentsPosted, ClosingChecklistResult.NotApplicable,
            "No independently-trackable Required Adjustment concept exists yet - covered by NoDraftJournalEntries/NoPendingDepreciationRuns."));

        return items;
    }
}
