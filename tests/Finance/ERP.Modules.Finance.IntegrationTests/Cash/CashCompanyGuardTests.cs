using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Cash;

/// <summary>Cross-company isolation for CashAccount/CashTransaction - mirrors VoucherCompanyGuardTests exactly.</summary>
public class CashCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CashAccount CreateAccount(Guid companyId) =>
        CashAccount.Create(Guid.NewGuid(), companyId, "CASH-001", "Cash Drawer", CashAccountType.Cash, Guid.NewGuid(), null, null, 0m, ActorId);

    private static CashTransaction CreateTransaction(Guid companyId) =>
        CashTransaction.Create(
            Guid.NewGuid(), companyId, "CR-0001", Guid.NewGuid(), CashTransactionType.Receipt, 100m, new DateOnly(2026, 1, 15),
            Guid.NewGuid(), "Test", Guid.NewGuid(), null, null, null, null, true, ActorId);

    [Fact]
    public void CashAccount_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var account = CreateAccount(Guid.NewGuid());

        var act = () => account.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void CashAccount_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var account = CreateAccount(companyId);

        var act = () => account.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void CashTransaction_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var transaction = CreateTransaction(Guid.NewGuid());

        var act = () => transaction.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void CashTransaction_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var transaction = CreateTransaction(companyId);

        var act = () => transaction.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
