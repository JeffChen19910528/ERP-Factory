using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Organization.UnitTests.Domain;

public class CompanyTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Company CreateCompany() => Company.Create(
        TenantId, "acme", "Acme Corp", "12345678", "TAX-001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);

    [Fact]
    public void Create_Should_CreateDraftCompany()
    {
        var company = CreateCompany();

        company.Code.Should().Be("ACME");
        company.Status.Should().Be(CompanyStatus.Draft);
        company.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CompanyCreated");
    }

    [Theory]
    [InlineData("a")]
    [InlineData("")]
    public void Create_Should_Throw_When_CodeInvalid(string code)
    {
        var act = () => Company.Create(TenantId, code, "Acme Corp", "12345678", "TAX-001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMPANY_CODE_INVALID");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var company = CreateCompany();

        company.SubmitForApproval(ActorId);
        company.Status.Should().Be(CompanyStatus.PendingApproval);

        company.Activate(ActorId);
        company.Status.Should().Be(CompanyStatus.Active);
        company.CanTransactBusiness().Should().BeTrue();

        company.Suspend(ActorId);
        company.Status.Should().Be(CompanyStatus.Suspended);
        company.CanTransactBusiness().Should().BeFalse();

        company.Activate(ActorId);
        company.Status.Should().Be(CompanyStatus.Active);

        company.Deactivate(ActorId);
        company.Status.Should().Be(CompanyStatus.Inactive);

        company.Archive(ActorId);
        company.Status.Should().Be(CompanyStatus.Archived);
        company.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void SubmitForApproval_Should_Throw_When_NotDraft()
    {
        var company = CreateCompany();
        company.SubmitForApproval(ActorId);

        var act = () => company.SubmitForApproval(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMPANY_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var company = CreateCompany();

        var act = () => company.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMPANY_INVALID_TRANSITION");
    }

    [Fact]
    public void AddAddress_Should_ClearPreviousPrimary_When_NewPrimaryAdded()
    {
        var company = CreateCompany();
        company.AddAddress("123 Main St", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);

        company.AddAddress("456 Second St", null, "Taipei", null, "10002", "TW", isPrimary: true, ActorId);

        company.Addresses.Should().ContainSingle(a => a.IsPrimary);
        company.Addresses.Single(a => a.Line1 == "123 Main St").IsPrimary.Should().BeFalse();
    }

    [Fact]
    public void SetSetting_Should_UpsertByKey()
    {
        var company = CreateCompany();

        company.SetSetting("theme", "dark", ActorId);
        company.SetSetting("theme", "light", ActorId);

        company.Settings.Should().ContainSingle(s => s.Key == "theme" && s.Value == "light");
    }
}
