using ERP.Modules.Finance.Domain.TaxPosting;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using TaxAccountMappingAggregate = ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;

namespace ERP.Modules.Finance.UnitTests.TaxPosting;

public class TaxAccountMappingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TaxProfileId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();

    [Fact]
    public void Create_Should_Throw_When_TaxProfileEmpty()
    {
        var act = () => TaxAccountMappingAggregate.Create(TenantId, CompanyId, Guid.Empty, TaxDirection.Input, AccountId, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_ACCOUNT_MAPPING_TAX_PROFILE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_AccountEmpty()
    {
        var act = () => TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Input, Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_ACCOUNT_MAPPING_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_And_BeActiveByDefault()
    {
        var mapping = TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Input, AccountId, ActorId);

        mapping.IsActive.Should().BeTrue();
        mapping.Direction.Should().Be(TaxDirection.Input);
        mapping.AccountId.Should().Be(AccountId);
    }

    [Fact]
    public void UpdateAccount_Should_Throw_When_AccountEmpty()
    {
        var mapping = TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Input, AccountId, ActorId);

        var act = () => mapping.UpdateAccount(Guid.Empty, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_ACCOUNT_MAPPING_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Activate_Deactivate_Should_ToggleIsActive()
    {
        var mapping = TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Output, AccountId, ActorId);

        mapping.Deactivate(ActorId);
        mapping.IsActive.Should().BeFalse();

        mapping.Activate(ActorId);
        mapping.IsActive.Should().BeTrue();
    }
}
