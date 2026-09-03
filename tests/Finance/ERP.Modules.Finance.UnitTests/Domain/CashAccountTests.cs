using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CashAccountTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid GlAccountId = Guid.NewGuid();

    private static CashAccount CreateAccount(CashAccountType type = CashAccountType.Cash, decimal openingBalance = 0m) =>
        CashAccount.Create(TenantId, CompanyId, "CASH-001", "Cash Drawer", type, GlAccountId, null, null, openingBalance, ActorId);

    [Fact]
    public void Create_Should_Throw_When_AccountCodeMissing()
    {
        var act = () => CashAccount.Create(TenantId, CompanyId, "  ", "Cash Drawer", CashAccountType.Cash, GlAccountId, null, null, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_LinkedGlAccountMissing()
    {
        var act = () => CashAccount.Create(TenantId, CompanyId, "CASH-001", "Cash Drawer", CashAccountType.Cash, Guid.Empty, null, null, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_GL_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_OpeningBalanceNegative()
    {
        var act = () => CreateAccount(openingBalance: -1m);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_OPENING_BALANCE_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_With_ActiveStatus()
    {
        var account = CreateAccount();

        account.Status.Should().Be(CashAccountStatus.Active);
        account.AccountCode.Should().Be("CASH-001");
    }

    [Fact]
    public void EnsurePostingAllowed_Should_Throw_When_NotActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        var act = account.EnsurePostingAllowed;

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_NOT_ACTIVE");
    }

    [Fact]
    public void Deactivate_Should_TransitionToInactive()
    {
        var account = CreateAccount();

        account.Deactivate(ActorId);

        account.Status.Should().Be(CashAccountStatus.Inactive);
    }

    [Fact]
    public void Deactivate_Should_Throw_When_NotActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        var act = () => account.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_INVALID_TRANSITION");
    }

    [Fact]
    public void Activate_Should_TransitionToActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        account.Activate(ActorId);

        account.Status.Should().Be(CashAccountStatus.Active);
    }

    [Fact]
    public void Close_Should_TransitionToClosed_FromAnyNonClosedStatus()
    {
        var account = CreateAccount();

        account.Close(ActorId);

        account.Status.Should().Be(CashAccountStatus.Closed);
    }

    [Fact]
    public void Close_Should_Throw_When_AlreadyClosed()
    {
        var account = CreateAccount();
        account.Close(ActorId);

        var act = () => account.Close(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_INVALID_TRANSITION");
    }

    [Fact]
    public void Update_Should_Throw_When_Closed()
    {
        var account = CreateAccount();
        account.Close(ActorId);

        var act = () => account.Update("New Name", null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_ACCOUNT_CLOSED");
    }

    [Fact]
    public void Update_Should_SetNameAndCustodian()
    {
        var account = CashAccount.Create(
            TenantId, CompanyId, "PC-001", "Petty Cash", CashAccountType.PettyCash, GlAccountId, null, "Original Custodian", 100m, ActorId);

        account.Update("Petty Cash Fund", "New Custodian", ActorId);

        account.AccountName.Should().Be("Petty Cash Fund");
        account.Custodian.Should().Be("New Custodian");
    }
}
