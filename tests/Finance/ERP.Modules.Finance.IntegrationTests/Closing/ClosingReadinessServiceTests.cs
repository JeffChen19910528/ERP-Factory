using ERP.Modules.Finance.Application.Closing.Services;
using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Domain.Cash;
using FluentAssertions;
using Moq;
using ClosingChecklistItemType = global::ERP.Modules.Finance.Domain.Closing.ClosingChecklistItemType;
using ClosingChecklistResult = global::ERP.Modules.Finance.Domain.Closing.ClosingChecklistResult;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Verifies ClosingReadinessService.RunPeriodChecklistAsync against every already-shipped Finance
/// capability's own repository, mocked - one test per ClosingChecklistItemType proving both Passed and Failed
/// outcomes, and that the 3 not-yet-built items always resolve to NotApplicable (docs/specifications/usecases/
/// finance/FinancialClosing.md, "Closing Checklist").</summary>
public sealed class ClosingReadinessServiceTests
{
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly FiscalPeriodEndDate = new(2026, 1, 31);
    private static readonly Guid ActiveCashAccountId = Guid.NewGuid();
    private static readonly Guid ActiveBankAccountId = Guid.NewGuid();

    private readonly Mock<IJournalEntryRepository> _journalEntryRepository = new();
    private readonly Mock<IVoucherRepository> _voucherRepository = new();
    private readonly Mock<ISupplierInvoiceRepository> _supplierInvoiceRepository = new();
    private readonly Mock<ICustomerInvoiceRepository> _customerInvoiceRepository = new();
    private readonly Mock<ICashPeriodClosingRepository> _cashPeriodClosingRepository = new();
    private readonly Mock<ICashAccountRepository> _cashAccountRepository = new();
    private readonly Mock<IBankPeriodClosingRepository> _bankPeriodClosingRepository = new();
    private readonly Mock<IBankAccountRepository> _bankAccountRepository = new();
    private readonly Mock<IDepreciationRunRepository> _depreciationRunRepository = new();
    private readonly Mock<IDepreciationScheduleRepository> _depreciationScheduleRepository = new();
    private readonly Mock<IFixedAssetRepository> _fixedAssetRepository = new();

    private ClosingReadinessService CreateService() => new(
        _journalEntryRepository.Object, _voucherRepository.Object, _supplierInvoiceRepository.Object, _customerInvoiceRepository.Object,
        _cashPeriodClosingRepository.Object, _cashAccountRepository.Object, _bankPeriodClosingRepository.Object, _bankAccountRepository.Object,
        _depreciationRunRepository.Object, _depreciationScheduleRepository.Object, _fixedAssetRepository.Object);

    public ClosingReadinessServiceTests()
    {
        // Default: everything passes, no accounts, nothing pending.
        _journalEntryRepository.Setup(r => r.HasDraftEntryForPeriodsAsync(CompanyId, It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync(false);
        _voucherRepository.Setup(r => r.CountOutstandingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(0);
        _supplierInvoiceRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(0);
        _customerInvoiceRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(0);
        _cashAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default)).ReturnsAsync([]);
        _bankAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default)).ReturnsAsync([]);
        _depreciationRunRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(0);
        _depreciationScheduleRepository.Setup(r => r.HasDepreciationDueForPeriodAsync(CompanyId, FiscalPeriodId, FiscalPeriodEndDate, default))
            .ReturnsAsync(false);
        _fixedAssetRepository.Setup(r => r.CountPendingTransactionsByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(0);
    }

    private async Task<IReadOnlyList<ClosingChecklistItemResult>> RunAsync() =>
        await CreateService().RunPeriodChecklistAsync(CompanyId, FiscalPeriodId, FiscalPeriodEndDate, CancellationToken.None);

    [Fact]
    public async Task AllItems_Should_Be_Present_And_AllPassOrNotApplicable_When_NothingOutstanding()
    {
        var items = await RunAsync();

        items.Should().HaveCount(11);
        items.Should().OnlyContain(i => i.Result != ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoDraftJournalEntries_Should_Fail_When_DraftEntryExists()
    {
        _journalEntryRepository.Setup(r => r.HasDraftEntryForPeriodsAsync(CompanyId, It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync(true);

        var items = await RunAsync();

        Item(items, ClosingChecklistItemType.NoDraftJournalEntries).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoDraftJournalEntries_Should_Pass_When_NoDraftEntry() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoDraftJournalEntries).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task NoDraftOrPendingVouchers_Should_Fail_When_OutstandingVouchersExist()
    {
        _voucherRepository.Setup(r => r.CountOutstandingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(2);

        Item(await RunAsync(), ClosingChecklistItemType.NoDraftOrPendingVouchers).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoDraftOrPendingVouchers_Should_Pass_When_NoneOutstanding() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoDraftOrPendingVouchers).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task NoPendingSupplierInvoices_Should_Fail_When_PendingInvoicesExist()
    {
        _supplierInvoiceRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(1);

        Item(await RunAsync(), ClosingChecklistItemType.NoPendingSupplierInvoices).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoPendingSupplierInvoices_Should_Pass_When_NonePending() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoPendingSupplierInvoices).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task NoPendingCustomerInvoices_Should_Fail_When_PendingInvoicesExist()
    {
        _customerInvoiceRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(1);

        Item(await RunAsync(), ClosingChecklistItemType.NoPendingCustomerInvoices).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoPendingCustomerInvoices_Should_Pass_When_NonePending() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoPendingCustomerInvoices).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task CashPeriodClosingComplete_Should_Fail_When_ActiveCashAccountHasNoClosingRow()
    {
        _cashAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default))
            .ReturnsAsync([CashAccount.Create(Guid.NewGuid(), CompanyId, "CASH-001", "Petty Cash", CashAccountType.PettyCash, Guid.NewGuid(), null, null, 0m, Guid.NewGuid())]);
        _cashPeriodClosingRepository.Setup(r => r.ExistsAsync(CompanyId, ActiveCashAccountId, FiscalPeriodId, default)).ReturnsAsync(false);

        Item(await RunAsync(), ClosingChecklistItemType.CashPeriodClosingComplete).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task CashPeriodClosingComplete_Should_Pass_When_EveryActiveAccountHasClosingRow()
    {
        var account = CashAccount.Create(Guid.NewGuid(), CompanyId, "CASH-001", "Petty Cash", CashAccountType.PettyCash, Guid.NewGuid(), null, null, 0m, Guid.NewGuid());
        _cashAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default)).ReturnsAsync([account]);
        _cashPeriodClosingRepository.Setup(r => r.ExistsAsync(CompanyId, account.Id, FiscalPeriodId, default)).ReturnsAsync(true);

        Item(await RunAsync(), ClosingChecklistItemType.CashPeriodClosingComplete).Result.Should().Be(ClosingChecklistResult.Passed);
    }

    [Fact]
    public async Task CashPeriodClosingComplete_Should_Pass_When_NoActiveCashAccounts() =>
        Item(await RunAsync(), ClosingChecklistItemType.CashPeriodClosingComplete).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task BankPeriodClosingComplete_Should_Fail_When_ActiveBankAccountHasNoClosingRow()
    {
        var account = BankAccount.Create(
            Guid.NewGuid(), CompanyId, "BANK-001", "Operating", "Test Bank", null, "1234567890", null, null, Guid.NewGuid(), null, 0m,
            new DateOnly(2026, 1, 1), Guid.NewGuid());
        _bankAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default)).ReturnsAsync([account]);
        _bankPeriodClosingRepository.Setup(r => r.ExistsAsync(CompanyId, account.Id, FiscalPeriodId, default)).ReturnsAsync(false);

        Item(await RunAsync(), ClosingChecklistItemType.BankPeriodClosingComplete).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task BankPeriodClosingComplete_Should_Pass_When_EveryActiveAccountHasClosingRow()
    {
        var account = BankAccount.Create(
            Guid.NewGuid(), CompanyId, "BANK-001", "Operating", "Test Bank", null, "1234567890", null, null, Guid.NewGuid(), null, 0m,
            new DateOnly(2026, 1, 1), Guid.NewGuid());
        _bankAccountRepository.Setup(r => r.GetAllActiveByCompanyAsync(CompanyId, default)).ReturnsAsync([account]);
        _bankPeriodClosingRepository.Setup(r => r.ExistsAsync(CompanyId, account.Id, FiscalPeriodId, default)).ReturnsAsync(true);

        Item(await RunAsync(), ClosingChecklistItemType.BankPeriodClosingComplete).Result.Should().Be(ClosingChecklistResult.Passed);
    }

    [Fact]
    public async Task NoPendingDepreciationRuns_Should_Fail_When_PendingRunsExist()
    {
        _depreciationRunRepository.Setup(r => r.CountPendingByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(1);

        Item(await RunAsync(), ClosingChecklistItemType.NoPendingDepreciationRuns).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoPendingDepreciationRuns_Should_Fail_When_DepreciationDueButNotRun()
    {
        _depreciationScheduleRepository.Setup(r => r.HasDepreciationDueForPeriodAsync(CompanyId, FiscalPeriodId, FiscalPeriodEndDate, default))
            .ReturnsAsync(true);

        Item(await RunAsync(), ClosingChecklistItemType.NoPendingDepreciationRuns).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoPendingDepreciationRuns_Should_Pass_When_NeitherConditionHolds() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoPendingDepreciationRuns).Result.Should().Be(ClosingChecklistResult.Passed);

    [Fact]
    public async Task NoPendingFixedAssetTransactions_Should_Fail_When_PendingTransactionsExist()
    {
        _fixedAssetRepository.Setup(r => r.CountPendingTransactionsByPeriodAsync(CompanyId, FiscalPeriodId, default)).ReturnsAsync(1);

        Item(await RunAsync(), ClosingChecklistItemType.NoPendingFixedAssetTransactions).Result.Should().Be(ClosingChecklistResult.Failed);
    }

    [Fact]
    public async Task NoPendingFixedAssetTransactions_Should_Pass_When_NonePending() =>
        Item(await RunAsync(), ClosingChecklistItemType.NoPendingFixedAssetTransactions).Result.Should().Be(ClosingChecklistResult.Passed);

    [Theory]
    [InlineData(ClosingChecklistItemType.ExchangeDifferencePosted)]
    [InlineData(ClosingChecklistItemType.TaxPostingComplete)]
    [InlineData(ClosingChecklistItemType.RequiredAdjustmentsPosted)]
    public async Task NotYetBuiltItems_Should_AlwaysBe_NotApplicable(ClosingChecklistItemType itemType) =>
        Item(await RunAsync(), itemType).Result.Should().Be(ClosingChecklistResult.NotApplicable);

    private static ClosingChecklistItemResult Item(IReadOnlyList<ClosingChecklistItemResult> items, ClosingChecklistItemType itemType) =>
        items.Single(i => i.ItemType == itemType);
}
