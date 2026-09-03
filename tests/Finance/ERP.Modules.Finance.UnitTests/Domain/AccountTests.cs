using ERP.Modules.Finance.Domain.Accounts;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class AccountTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    private static Account CreateAccount(
        string code = "1000", AccountGroup group = AccountGroup.Asset, AccountCategory category = AccountCategory.CurrentAsset,
        AccountType type = AccountType.Cash, Guid? parentAccountId = null, AccountGroup? parentAccountGroup = null) =>
        Account.Create(
            TenantId, CompanyId, code, "Cash", group, category, type, parentAccountId, parentAccountGroup, true, null,
            EffectiveDate, null, ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus_And_UppercaseCode()
    {
        var account = CreateAccount(code: "cash-1000");

        account.Status.Should().Be(AccountStatus.Active);
        account.AccountCode.Should().Be("CASH-1000");
        account.CompanyId.Should().Be(CompanyId);
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => CreateAccount(code: "");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_CategoryGroupMismatch()
    {
        var act = () => CreateAccount(group: AccountGroup.Asset, category: AccountCategory.CurrentLiability, type: AccountType.AccountsPayable);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_CATEGORY_GROUP_MISMATCH");
    }

    [Fact]
    public void Create_Should_Throw_When_TypeCategoryMismatch()
    {
        var act = () => CreateAccount(group: AccountGroup.Liability, category: AccountCategory.CurrentLiability, type: AccountType.Cash);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_TYPE_CATEGORY_MISMATCH");
    }

    [Fact]
    public void Create_Should_Throw_When_ChildGroupDoesNotMatchParent()
    {
        var act = () => CreateAccount(
            code: "1100", group: AccountGroup.Liability, category: AccountCategory.CurrentLiability, type: AccountType.AccountsPayable,
            parentAccountId: Guid.NewGuid(), parentAccountGroup: AccountGroup.Asset);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_GROUP_MUST_MATCH_PARENT");
    }

    [Fact]
    public void Create_Should_Succeed_When_ChildGroupMatchesParent()
    {
        var account = CreateAccount(
            code: "1100", group: AccountGroup.Asset, category: AccountCategory.CurrentAsset, type: AccountType.Cash,
            parentAccountId: Guid.NewGuid(), parentAccountGroup: AccountGroup.Asset);

        account.AccountGroup.Should().Be(AccountGroup.Asset);
    }

    [Fact]
    public void Update_Should_Throw_When_CategoryGroupMismatch()
    {
        var account = CreateAccount();

        var act = () => account.Update("Cash Updated", AccountCategory.CurrentLiability, AccountType.AccountsPayable, true, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_CATEGORY_GROUP_MISMATCH");
    }

    [Fact]
    public void Update_Should_Throw_When_TypeCategoryMismatch()
    {
        var account = CreateAccount();

        var act = () => account.Update("Cash Updated", AccountCategory.CurrentAsset, AccountType.AccountsPayable, true, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_TYPE_CATEGORY_MISMATCH");
    }

    [Fact]
    public void Update_Should_ChangeMutableFields_ButNotCodeOrGroup()
    {
        var account = CreateAccount();

        account.Update("Petty Cash", AccountCategory.FixedAsset, AccountType.MachineryEquipment, false, null, "note", ActorId);

        account.AccountName.Should().Be("Petty Cash");
        account.AccountCategory.Should().Be(AccountCategory.FixedAsset);
        account.AccountType.Should().Be(AccountType.MachineryEquipment);
        account.IsPostingAllowed.Should().BeFalse();
        account.Remark.Should().Be("note");
        account.AccountCode.Should().Be("1000");
        account.AccountGroup.Should().Be(AccountGroup.Asset);
    }

    [Fact]
    public void Reparent_Should_Throw_When_SelfParent()
    {
        var account = CreateAccount();

        var act = () => account.Reparent(account.Id, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CANNOT_BE_OWN_PARENT");
    }

    [Fact]
    public void Reparent_Should_Throw_When_NewParentGroupMismatches()
    {
        var account = CreateAccount();

        var act = () => account.Reparent(Guid.NewGuid(), AccountGroup.Liability, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_GROUP_MUST_MATCH_PARENT");
    }

    [Fact]
    public void Reparent_Should_Succeed_When_GroupsMatch()
    {
        var account = CreateAccount();
        var newParentId = Guid.NewGuid();

        account.Reparent(newParentId, AccountGroup.Asset, ActorId);

        account.ParentAccountId.Should().Be(newParentId);
    }

    [Fact]
    public void Activate_Should_Throw_When_NotInactive()
    {
        var account = CreateAccount();

        var act = () => account.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_INVALID_TRANSITION");
    }

    [Fact]
    public void Deactivate_Then_Activate_Should_ToggleStatus()
    {
        var account = CreateAccount();

        account.Deactivate(ActorId);
        account.Status.Should().Be(AccountStatus.Inactive);

        account.Activate(ActorId);
        account.Status.Should().Be(AccountStatus.Active);
    }

    [Fact]
    public void Close_Should_SetStatusAndClosingDate()
    {
        var account = CreateAccount();

        account.Close(ActorId);

        account.Status.Should().Be(AccountStatus.Closed);
        account.ClosingDate.Should().NotBeNull();
    }

    [Theory]
    [InlineData("Update")]
    [InlineData("Reparent")]
    [InlineData("Activate")]
    [InlineData("Deactivate")]
    [InlineData("Close")]
    public void MutatingMethod_Should_Throw_When_Closed(string methodName)
    {
        var account = CreateAccount();
        account.Close(ActorId);

        Action act = methodName switch
        {
            "Update" => () => account.Update("New Name", AccountCategory.CurrentAsset, AccountType.Cash, true, null, null, ActorId),
            "Reparent" => () => account.Reparent(Guid.NewGuid(), AccountGroup.Asset, ActorId),
            "Activate" => () => account.Activate(ActorId),
            "Deactivate" => () => account.Deactivate(ActorId),
            "Close" => () => account.Close(ActorId),
            _ => throw new InvalidOperationException()
        };

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");
    }
}
