using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetCashBalanceSummary;
using ERP.SharedKernel.Context;
using FluentAssertions;
using MediatR;
using Moq;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashAccountType = global::ERP.Modules.Finance.Domain.Cash.CashAccountType;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetCashBalanceSummaryQueryHandler's own "every Active Cash Account, summed" roll-up.
/// ISender is mocked so GetCashBalanceQuery's own real balance computation is never re-implemented here -
/// only the roll-up/aggregation behavior is under test.</summary>
public sealed class GetCashBalanceSummaryQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CashAccountAggregate CreateAccount(Guid companyId, string code) =>
        CashAccountAggregate.Create(TenantId, companyId, code, $"{code} Cash", CashAccountType.PettyCash, Guid.NewGuid(), null, null, 0m, ActorId);

    [Fact]
    public async Task Handle_Should_ReturnZeroTotal_When_NoActiveCashAccounts()
    {
        var companyId = Guid.NewGuid();
        var accountRepo = new Mock<ICashAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var sender = new Mock<ISender>();
        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());

        var handler = new GetCashBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetCashBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().BeEmpty();
        result.TotalBalance.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ReturnSingleAccountBalance_When_OneActiveCashAccount()
    {
        var companyId = Guid.NewGuid();
        var account = CreateAccount(companyId, "CASH-01");
        var accountRepo = new Mock<ICashAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([account]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetCashBalanceQuery>(q => q.CompanyId == companyId && q.CashAccountId == account.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceDto(account.Id, "CASH-01", "CASH-01 Cash", 0m, 250m));

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetCashBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetCashBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().ContainSingle();
        result.TotalBalance.Should().Be(250m);
    }

    [Fact]
    public async Task Handle_Should_SumEveryAccount_When_MultipleActiveCashAccounts()
    {
        var companyId = Guid.NewGuid();
        var account1 = CreateAccount(companyId, "CASH-01");
        var account2 = CreateAccount(companyId, "CASH-02");
        var accountRepo = new Mock<ICashAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyId, It.IsAny<CancellationToken>())).ReturnsAsync([account1, account2]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetCashBalanceQuery>(q => q.CashAccountId == account1.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceDto(account1.Id, "CASH-01", "CASH-01 Cash", 0m, 100m));
        sender.Setup(s => s.Send(It.Is<GetCashBalanceQuery>(q => q.CashAccountId == account2.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceDto(account2.Id, "CASH-02", "CASH-02 Cash", 0m, 175m));

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetCashBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, currentUser);

        var result = await handler.Handle(new GetCashBalanceSummaryQuery(), CancellationToken.None);

        result.Accounts.Should().HaveCount(2);
        result.TotalBalance.Should().Be(275m);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var accountA = CreateAccount(companyA, "CASH-A");
        var accountB = CreateAccount(companyB, "CASH-B");

        var accountRepo = new Mock<ICashAccountRepository>();
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyA, It.IsAny<CancellationToken>())).ReturnsAsync([accountA]);
        accountRepo.Setup(r => r.GetAllActiveByCompanyAsync(companyB, It.IsAny<CancellationToken>())).ReturnsAsync([accountB]);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetCashBalanceQuery>(q => q.CompanyId == companyA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceDto(accountA.Id, "CASH-A", "CASH-A Cash", 0m, 10m));
        sender.Setup(s => s.Send(It.Is<GetCashBalanceQuery>(q => q.CompanyId == companyB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CashBalanceDto(accountB.Id, "CASH-B", "CASH-B Cash", 0m, 9999m));

        var handlerForCompanyA = new GetCashBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetCashBalanceSummaryQueryHandler(accountRepo.Object, sender.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetCashBalanceSummaryQuery(), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetCashBalanceSummaryQuery(), CancellationToken.None);

        resultA.TotalBalance.Should().Be(10m);
        resultB.TotalBalance.Should().Be(9999m);
    }
}
