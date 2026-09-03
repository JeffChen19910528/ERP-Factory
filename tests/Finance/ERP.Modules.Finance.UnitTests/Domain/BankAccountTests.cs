using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class BankAccountTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid GlAccountId = Guid.NewGuid();
    private static readonly DateOnly OpeningBalanceDate = new(2026, 1, 1);

    private static BankAccount CreateAccount(decimal openingBalance = 0m, string accountNumber = "1234567890") =>
        BankAccount.Create(
            TenantId, CompanyId, "BANK-001", "Operating Account", "First National Bank", "Main Branch", accountNumber, "IBAN123", "SWIFTXX",
            GlAccountId, null, openingBalance, OpeningBalanceDate, ActorId);

    [Fact]
    public void Create_Should_Throw_When_AccountCodeMissing()
    {
        var act = () => BankAccount.Create(
            TenantId, CompanyId, "  ", "Operating Account", "Bank", null, "123", null, null, GlAccountId, null, 0m, OpeningBalanceDate, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AccountNumberMissing()
    {
        var act = () => BankAccount.Create(
            TenantId, CompanyId, "BANK-001", "Operating Account", "Bank", null, "  ", null, null, GlAccountId, null, 0m, OpeningBalanceDate,
            ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_LinkedGlAccountMissing()
    {
        var act = () => BankAccount.Create(
            TenantId, CompanyId, "BANK-001", "Operating Account", "Bank", null, "123", null, null, Guid.Empty, null, 0m, OpeningBalanceDate,
            ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_GL_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_OpeningBalanceNegative()
    {
        var act = () => CreateAccount(openingBalance: -1m);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_OPENING_BALANCE_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_With_ActiveStatus()
    {
        var account = CreateAccount();

        account.Status.Should().Be(BankAccountStatus.Active);
        account.AccountCode.Should().Be("BANK-001");
    }

    [Fact]
    public void EnsurePostingAllowed_Should_Throw_When_NotActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        var act = account.EnsurePostingAllowed;

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_NOT_ACTIVE");
    }

    [Fact]
    public void Deactivate_Should_TransitionToInactive()
    {
        var account = CreateAccount();

        account.Deactivate(ActorId);

        account.Status.Should().Be(BankAccountStatus.Inactive);
    }

    [Fact]
    public void Deactivate_Should_Throw_When_NotActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        var act = () => account.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_INVALID_TRANSITION");
    }

    [Fact]
    public void Activate_Should_TransitionToActive()
    {
        var account = CreateAccount();
        account.Deactivate(ActorId);

        account.Activate(ActorId);

        account.Status.Should().Be(BankAccountStatus.Active);
    }

    [Fact]
    public void Close_Should_TransitionToClosed_FromAnyNonClosedStatus()
    {
        var account = CreateAccount();

        account.Close(ActorId);

        account.Status.Should().Be(BankAccountStatus.Closed);
    }

    [Fact]
    public void Close_Should_Throw_When_AlreadyClosed()
    {
        var account = CreateAccount();
        account.Close(ActorId);

        var act = () => account.Close(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_INVALID_TRANSITION");
    }

    [Fact]
    public void Update_Should_Throw_When_Closed()
    {
        var account = CreateAccount();
        account.Close(ActorId);

        var act = () => account.Update("New Name", "New Bank", null, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_ACCOUNT_CLOSED");
    }

    [Fact]
    public void Update_Should_SetFields()
    {
        var account = CreateAccount();

        account.Update("New Name", "New Bank", "New Branch", "SWIFT2", ActorId);

        account.AccountName.Should().Be("New Name");
        account.BankName.Should().Be("New Bank");
        account.BranchName.Should().Be("New Branch");
        account.SwiftCode.Should().Be("SWIFT2");
    }

    [Theory]
    [InlineData("1234567890", "****7890")]
    [InlineData("12", "****12")]
    [InlineData("", "****")]
    public void Mask_Should_ShowOnlyLastFourDigits(string accountNumber, string expected)
    {
        BankAccount.Mask(accountNumber).Should().Be(expected);
    }
}
