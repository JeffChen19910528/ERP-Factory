using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankDeposit;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashPayment;
using ERP.Modules.Finance.Application.Closing.Commands.CreatePeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;
using ERP.Modules.Finance.Application.JournalEntries.Commands.CreateJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Domain.Cash;
using ERP.Modules.Finance.Domain.Vouchers;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>
/// After a Fiscal Period reaches Closed via THIS sprint's own PeriodClosing pipeline (never a direct
/// FiscalYear.CloseFiscalPeriod call), attempting to Create new documents dated into it must still be rejected
/// by each command's own PRE-EXISTING FiscalPeriodResolution.RequireOpenAsync/Cash-Bank guard - proving
/// Financial Closing needed no changes to any other command handler (Acceptance Criteria,
/// docs/specifications/usecases/finance/FinancialClosing.md). A representative subset (Voucher, Journal Entry,
/// Cash Payment, Bank Deposit) is exercised; the remaining document types (Supplier/Customer Invoice,
/// Depreciation Run) share the identical FiscalPeriodResolution.RequireOpenAsync call verified here and were
/// confirmed by direct source read rather than duplicated end-to-end here (see final report).
/// </summary>
public sealed class ClosedPeriodPostingRegressionTests : ClosingIntegrationTestBase
{
    private const string PeriodTargetModule = "Finance.PeriodClosing";

    private async Task<Guid> CloseFirstPeriodAsync(IServiceProvider services, Guid fiscalYearId)
    {
        var sender = services.GetRequiredService<ISender>();
        var publisher = services.GetRequiredService<IPublisher>();
        var fiscalYearRepository = services.GetRequiredService<IFiscalYearRepository>();
        var periodClosingRepository = services.GetRequiredService<IPeriodClosingRepository>();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var periodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        var closingId = await sender.Send(new CreatePeriodClosingCommand(periodId, ClosingType.PeriodClose, "Month-end close"));
        await sender.Send(new SubmitPeriodClosingCommand(closingId, null, ClosingType.PeriodClose));
        var submitted = await periodClosingRepository.GetByIdAsync(closingId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, PeriodTargetModule, closingId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        return periodId;
    }

    [Fact]
    public async Task CreateVoucher_Should_Throw_FISCAL_PERIOD_NOT_OPEN_When_DatedIntoClosedPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var closedPeriodId = await CloseFirstPeriodAsync(scope.ServiceProvider, fixture.FiscalYearId);

        var act = async () => await sender.Send(new CreateVoucherCommand(
            "V-0001", VoucherType.Journal, closedPeriodId, new DateOnly(2026, 1, 15), "Regression check",
            [
                new VoucherLineRequest(fixture.CashGlAccountId, 100m, 0m, null, null),
                new VoucherLineRequest(fixture.CounterpartAccountId, 0m, 100m, null, null)
            ]));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task CreateJournalEntry_Should_Throw_FISCAL_PERIOD_NOT_OPEN_When_DatedIntoClosedPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var closedPeriodId = await CloseFirstPeriodAsync(scope.ServiceProvider, fixture.FiscalYearId);

        var act = async () => await sender.Send(new CreateJournalEntryCommand(
            closedPeriodId, new DateOnly(2026, 1, 15), "Regression check", null, null,
            [
                new JournalEntryLineRequest(fixture.CashGlAccountId, 100m, 0m, null, null),
                new JournalEntryLineRequest(fixture.CounterpartAccountId, 0m, 100m, null, null)
            ]));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task CreateCashPayment_Should_Throw_FISCAL_PERIOD_NOT_OPEN_When_DatedIntoClosedPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var closedPeriodId = await CloseFirstPeriodAsync(scope.ServiceProvider, fixture.FiscalYearId);

        var cashAccountRepository = scope.ServiceProvider.GetRequiredService<ICashAccountRepository>();
        var cashAccount = CashAccount.Create(TenantId, CompanyId, "CASH-REG-001", "Regression Cash", CashAccountType.PettyCash, fixture.CashGlAccountId, null, null, 0m, ActorId);
        cashAccountRepository.Add(cashAccount);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);

        var act = async () => await sender.Send(new CreateCashPaymentCommand(
            "CP-REG-0001", cashAccount.Id, 50m, new DateOnly(2026, 1, 15), closedPeriodId, "Regression check", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task CreateBankDeposit_Should_Throw_FISCAL_PERIOD_NOT_OPEN_When_DatedIntoClosedPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var closedPeriodId = await CloseFirstPeriodAsync(scope.ServiceProvider, fixture.FiscalYearId);

        var bankAccountRepository = scope.ServiceProvider.GetRequiredService<IBankAccountRepository>();
        var bankAccount = BankAccount.Create(
            TenantId, CompanyId, "BANK-REG-001", "Regression Bank", "Test Bank", null, "1234567890", null, null, fixture.BankGlAccountId, null,
            0m, new DateOnly(2026, 1, 1), ActorId);
        bankAccountRepository.Add(bankAccount);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);

        var act = async () => await sender.Send(new CreateBankDepositCommand(
            "BD-REG-0001", bankAccount.Id, 50m, new DateOnly(2026, 1, 15), closedPeriodId, "Regression check", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("FISCAL_PERIOD_NOT_OPEN");
    }
}
