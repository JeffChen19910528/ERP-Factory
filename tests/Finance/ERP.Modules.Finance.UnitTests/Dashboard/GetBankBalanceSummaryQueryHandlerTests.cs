using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBankBalanceSummary;
using FluentAssertions;
using MediatR;
using Moq;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetBankBalanceSummaryQueryHandler's own "every Active Bank Account, summed" roll-up,
/// mirroring GetCashBalanceSummaryQueryHandlerTests' own shape exactly.</summary>
public sealed class GetBankBalanceSummaryQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static BankAccountAggregate CreateAccount(Guid companyId, string code) =>
        BankAccountAggregate.Create(
            TenantId, companyId, code, $"{code} Bank", "Test Bank", null, "1234567890", null, null, Guid.NewGuid(), null, 0m,
            new DateOnly(2026, 1, 1), ActorId);

    [Fact]
    public async Task Handle_Should_ReturnZeroTotal_When_NoActiveBankAccounts()
    {
        var companyId = Guid.NewGuid();
        var accountRepo = new Mock<IBankAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var sender = new Mock<ISender>();
        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());

        var handler = new GetBankBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetBankBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().BeEmpty();
        result.TotalBalance.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ReturnSingleAccountBalance_When_OneActiveBankAccount()
    {
        var companyId = Guid.NewGuid();
        var account = CreateAccount(companyId, "BANK-01");
        var accountRepo = new Mock<IBankAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([account]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetBankBalanceQuery>(q => q.CompanyId == companyId && q.BankAccountId == account.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceDto(account.Id, "BANK-01", "BANK-01 Bank", 0m, 5000m));

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetBankBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetBankBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().ContainSingle();
        result.TotalBalance.Should().Be(5000m);
    }

    [Fact]
    public async Task Handle_Should_SumEveryAccount_When_MultipleActiveBankAccounts()
    {
        var companyId = Guid.NewGuid();
        var account1 = CreateAccount(companyId, "BANK-01");
        var account2 = CreateAccount(companyId, "BANK-02");
        var accountRepo = new Mock<IBankAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([account1, account2]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetBankBalanceQuery>(q => q.BankAccountId == account1.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceDto(account1.Id, "BANK-01", "BANK-01 Bank", 0m, 1000m));
        sender.Setup(s => s.Send(It.Is<GetBankBalanceQuery>(q => q.BankAccountId == account2.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceDto(account2.Id, "BANK-02", "BANK-02 Bank", 0m, 2500m));

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetBankBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetBankBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().HaveCount(2);
        result.TotalBalance.Should().Be(3500m);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var accountA = CreateAccount(companyA, "BANK-A");
        var accountB = CreateAccount(companyB, "BANK-B");

        var accountRepo = new Mock<IBankAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyA, It.IsAny<CancellationToken>())).ReturnsAsync([accountA]);
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyB, It.IsAny<CancellationToken>())).ReturnsAsync([accountB]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetBankBalanceQuery>(q => q.CompanyId == companyA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceDto(accountA.Id, "BANK-A", "BANK-A Bank", 0m, 20m));
        sender.Setup(s => s.Send(It.Is<GetBankBalanceQuery>(q => q.CompanyId == companyB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceDto(accountB.Id, "BANK-B", "BANK-B Bank", 0m, 8888m));

        var handlerForCompanyA = new GetBankBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetBankBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetBankBalanceSummaryQuery(), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetBankBalanceSummaryQuery(), CancellationToken.None);

        resultA.TotalBalance.Should().Be(20m);
        resultB.TotalBalance.Should().Be(8888m);
    }
}
