using ERP.Modules.Finance.Application.Bank.Services;
using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

/// <summary>Cross-company isolation for BankAccount/BankTransaction/BankStatement/BankReconciliation - mirrors
/// CashCompanyGuardTests exactly.</summary>
public class BankCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly SomeDate = new(2026, 1, 1);

    private static BankAccount CreateAccount(Guid companyId) =>
        BankAccount.Create(
            Guid.NewGuid(), companyId, "BANK-001", "Operating Account", "Bank", null, "1234567890", null, null, Guid.NewGuid(), null, 0m,
            SomeDate, ActorId);

    private static BankTransaction CreateTransaction(Guid companyId) =>
        BankTransaction.Create(
            Guid.NewGuid(), companyId, "BT-0001", Guid.NewGuid(), BankTransactionType.Deposit, 100m, SomeDate, Guid.NewGuid(), "Test",
            Guid.NewGuid(), null, null, null, null, ActorId);

    private static BankStatement CreateStatement(Guid companyId) =>
        BankStatement.Create(Guid.NewGuid(), companyId, Guid.NewGuid(), SomeDate, SomeDate, SomeDate, 0m, 0m, "HASH", "file.csv", ActorId);

    private static BankReconciliation CreateReconciliation(Guid companyId) =>
        BankReconciliation.Create(Guid.NewGuid(), companyId, Guid.NewGuid(), Guid.NewGuid(), 0m, 0m, [], [], ActorId);

    [Fact]
    public void BankAccount_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var account = CreateAccount(Guid.NewGuid());

        var act = () => account.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void BankAccount_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var account = CreateAccount(companyId);

        var act = () => account.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void BankTransaction_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var transaction = CreateTransaction(Guid.NewGuid());

        var act = () => transaction.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void BankTransaction_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var transaction = CreateTransaction(companyId);

        var act = () => transaction.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void BankStatement_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var statement = CreateStatement(Guid.NewGuid());

        var act = () => statement.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void BankStatement_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var statement = CreateStatement(companyId);

        var act = () => statement.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void BankReconciliation_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var reconciliation = CreateReconciliation(Guid.NewGuid());

        var act = () => reconciliation.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void BankReconciliation_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(companyId);

        var act = () => reconciliation.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
