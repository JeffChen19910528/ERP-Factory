using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Tax.UnitTests.Domain;

public class TaxProfileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static TaxProfile CreateProfile() =>
        TaxProfile.Create(TenantId, CompanyId, "vat-std", "Standard VAT", TaxType.Vat, ActorId);

    [Fact]
    public void Create_Should_CreateDraftProfile()
    {
        var profile = CreateProfile();

        profile.Code.Should().Be("VAT-STD");
        profile.Status.Should().Be(TaxProfileStatus.Draft);
        profile.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "TaxProfileCreated");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var profile = CreateProfile();

        profile.Activate(ActorId);
        profile.Status.Should().Be(TaxProfileStatus.Active);
        profile.IsUsable().Should().BeTrue();

        profile.Deactivate(ActorId);
        profile.Status.Should().Be(TaxProfileStatus.Inactive);

        profile.Archive(ActorId);
        profile.Status.Should().Be(TaxProfileStatus.Archived);
        profile.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void AddRate_Should_Throw_When_Negative()
    {
        var profile = CreateProfile();

        var act = () => profile.AddRate(-1, new DateOnly(2026, 1, 1), null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_RATE_INVALID");
    }

    [Fact]
    public void AddRate_Should_Throw_When_ExpiryBeforeEffective()
    {
        var profile = CreateProfile();

        var act = () => profile.AddRate(5, new DateOnly(2026, 6, 1), new DateOnly(2026, 1, 1), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TAX_RATE_EXPIRY_BEFORE_EFFECTIVE");
    }

    [Fact]
    public void AddRate_Should_Throw_When_DateAlreadyHasRate()
    {
        var profile = CreateProfile();
        var date = new DateOnly(2026, 1, 1);
        profile.AddRate(5, date, null, ActorId);

        var act = () => profile.AddRate(6, date, null, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TAX_RATE_IMMUTABLE");
    }

    [Fact]
    public void GetRateAsOf_Should_ReturnRate_When_WithinEffectiveRange()
    {
        var profile = CreateProfile();
        profile.AddRate(5, new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), ActorId);
        profile.AddRate(7, new DateOnly(2026, 7, 1), null, ActorId);

        profile.GetRateAsOf(new DateOnly(2026, 3, 1))!.Rate.Should().Be(5);
        profile.GetRateAsOf(new DateOnly(2026, 8, 1))!.Rate.Should().Be(7);
    }

    [Fact]
    public void GetRateAsOf_Should_ReturnNull_When_RateExpired()
    {
        var profile = CreateProfile();
        profile.AddRate(5, new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), ActorId);

        profile.GetRateAsOf(new DateOnly(2026, 7, 15)).Should().BeNull();
    }
}
