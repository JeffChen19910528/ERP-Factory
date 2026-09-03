using ERP.Modules.Finance.Domain.PostingRules;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class PostingRuleTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Create_Should_Throw_When_EventTypeMissing()
    {
        var act = () => PostingRule.Create(TenantId, CompanyId, "", "In", Guid.NewGuid(), Guid.NewGuid(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "POSTING_RULE_EVENT_TYPE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_DebitAndCreditAccountsSame()
    {
        var accountId = Guid.NewGuid();

        var act = () => PostingRule.Create(TenantId, CompanyId, "InventoryTransactionPosted", "In", accountId, accountId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "POSTING_RULE_ACCOUNTS_MUST_DIFFER");
    }

    [Fact]
    public void Create_Should_SetActiveByDefault()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        rule.IsActive.Should().BeTrue();
        rule.Direction.Should().BeNull();
    }

    [Fact]
    public void Deactivate_Should_SetInactive_And_PreventFurtherModification()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        rule.Deactivate(ActorId);

        rule.IsActive.Should().BeFalse();

        var act = () => rule.Update(Guid.NewGuid(), Guid.NewGuid(), ActorId);
        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "POSTING_RULE_INACTIVE");
    }

    [Fact]
    public void Update_Should_ChangeAccounts()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        var newDebit = Guid.NewGuid();
        var newCredit = Guid.NewGuid();

        rule.Update(newDebit, newCredit, ActorId);

        rule.DebitAccountId.Should().Be(newDebit);
        rule.CreditAccountId.Should().Be(newCredit);
    }
}
