using ERP.Modules.Finance.Application.Bank.Commands.CreateBankDeposit;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankWithdrawal;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashPayment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashReceipt;
using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>
/// Business Rule 8's own additive Cash/Bank guard - closes the documented gap where a CashPeriodClosing/
/// BankPeriodClosing row exists for (AccountId, FiscalPeriodId) but a new dated Transaction was still allowed
/// through. Account-scoped: a different account with no such row must still succeed
/// (docs/specifications/usecases/finance/FinancialClosing.md, Business Rule 8). A representative subset of the
/// 12 guarded command handlers is exercised thoroughly (Cash Payment/Receipt, Bank Deposit/Withdrawal); the
/// remaining 8 share the identical one-line guard clause verified once per module in
/// ClosedPeriodPostingRegressionTests/manual source read (see final report).
/// </summary>
public sealed class CashBankPeriodClosingEnforcementTests : ClosingIntegrationTestBase
{
    private async Task<Guid> GetFirstOpenPeriodIdAsync(IServiceProvider services, Guid fiscalYearId)
    {
        var fiscalYearRepository = services.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        return fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;
    }

    private static async Task<Guid> SeedCashAccountAsync(IServiceProvider services, Guid glAccountId)
    {
        var repository = services.GetRequiredService<ICashAccountRepository>();
        var account = CashAccount.Create(TenantId, CompanyId, $"CASH-{Guid.NewGuid():N}"[..12], "Test Cash Account", CashAccountType.PettyCash, glAccountId, null, null, 0m, ActorId);
        repository.Add(account);
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
        return account.Id;
    }

    private static async Task<Guid> SeedBankAccountAsync(IServiceProvider services, Guid glAccountId)
    {
        var repository = services.GetRequiredService<IBankAccountRepository>();
        var account = BankAccount.Create(
            TenantId, CompanyId, $"BANK-{Guid.NewGuid():N}"[..12], "Test Bank Account", "Test Bank", null, "1234567890", null, null,
            glAccountId, null, 0m, new DateOnly(2026, 1, 1), ActorId);
        repository.Add(account);
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
        return account.Id;
    }

    private static async Task CloseCashPeriodAsync(IServiceProvider services, Guid cashAccountId, Guid fiscalPeriodId)
    {
        var repository = services.GetRequiredService<ICashPeriodClosingRepository>();
        repository.Add(CashPeriodClosing.Create(TenantId, CompanyId, cashAccountId, fiscalPeriodId, 0m, ActorId));
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
    }

    private static async Task CloseBankPeriodAsync(IServiceProvider services, Guid bankAccountId, Guid fiscalPeriodId)
    {
        var repository = services.GetRequiredService<IBankPeriodClosingRepository>();
        repository.Add(BankPeriodClosing.Create(TenantId, CompanyId, bankAccountId, fiscalPeriodId, 0m, ActorId));
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(CancellationToken.None);
    }

    [Fact]
    public async Task CreateCashPayment_Should_Throw_CASH_PERIOD_ALREADY_CLOSED_When_AccountHasClosingRowForPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var cashAccountId = await SeedCashAccountAsync(scope.ServiceProvider, fixture.CashGlAccountId);
        await CloseCashPeriodAsync(scope.ServiceProvider, cashAccountId, periodId);

        var act = async () => await sender.Send(new CreateCashPaymentCommand(
            "CP-0001", cashAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Office supplies", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("CASH_PERIOD_ALREADY_CLOSED");
    }

    [Fact]
    public async Task CreateCashPayment_Should_Succeed_For_DifferentAccount_With_NoClosingRow()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var closedCashAccountId = await SeedCashAccountAsync(scope.ServiceProvider, fixture.CashGlAccountId);
        await CloseCashPeriodAsync(scope.ServiceProvider, closedCashAccountId, periodId);
        var openCashAccountId = await SeedCashAccountAsync(scope.ServiceProvider, fixture.CashGlAccountId);

        var transactionId = await sender.Send(new CreateCashPaymentCommand(
            "CP-0002", openCashAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Office supplies", fixture.CounterpartAccountId));

        transactionId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task CreateCashReceipt_Should_Throw_CASH_PERIOD_ALREADY_CLOSED_When_AccountHasClosingRowForPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var cashAccountId = await SeedCashAccountAsync(scope.ServiceProvider, fixture.CashGlAccountId);
        await CloseCashPeriodAsync(scope.ServiceProvider, cashAccountId, periodId);

        var act = async () => await sender.Send(new CreateCashReceiptCommand(
            "CR-0001", cashAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Customer receipt", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("CASH_PERIOD_ALREADY_CLOSED");
    }

    [Fact]
    public async Task CreateBankDeposit_Should_Throw_BANK_PERIOD_ALREADY_CLOSED_When_AccountHasClosingRowForPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var bankAccountId = await SeedBankAccountAsync(scope.ServiceProvider, fixture.BankGlAccountId);
        await CloseBankPeriodAsync(scope.ServiceProvider, bankAccountId, periodId);

        var act = async () => await sender.Send(new CreateBankDepositCommand(
            "BD-0001", bankAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Deposit", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("BANK_PERIOD_ALREADY_CLOSED");
    }

    [Fact]
    public async Task CreateBankDeposit_Should_Succeed_For_DifferentAccount_With_NoClosingRow()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var closedBankAccountId = await SeedBankAccountAsync(scope.ServiceProvider, fixture.BankGlAccountId);
        await CloseBankPeriodAsync(scope.ServiceProvider, closedBankAccountId, periodId);
        var openBankAccountId = await SeedBankAccountAsync(scope.ServiceProvider, fixture.BankGlAccountId);

        var transactionId = await sender.Send(new CreateBankDepositCommand(
            "BD-0002", openBankAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Deposit", fixture.CounterpartAccountId));

        transactionId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task CreateBankWithdrawal_Should_Throw_BANK_PERIOD_ALREADY_CLOSED_When_AccountHasClosingRowForPeriod()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var periodId = await GetFirstOpenPeriodIdAsync(scope.ServiceProvider, fixture.FiscalYearId);
        var bankAccountId = await SeedBankAccountAsync(scope.ServiceProvider, fixture.BankGlAccountId);
        await CloseBankPeriodAsync(scope.ServiceProvider, bankAccountId, periodId);

        var act = async () => await sender.Send(new CreateBankWithdrawalCommand(
            "BW-0001", bankAccountId, 100m, new DateOnly(2026, 1, 15), periodId, "Withdrawal", fixture.CounterpartAccountId));

        var exception = await act.Should().ThrowAsync<BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("BANK_PERIOD_ALREADY_CLOSED");
    }
}
