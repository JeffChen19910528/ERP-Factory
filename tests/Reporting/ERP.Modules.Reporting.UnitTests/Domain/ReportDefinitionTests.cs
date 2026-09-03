using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Domain;

public class ReportDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ReportTemplate CreateTemplate() =>
        new([new ReportTemplateColumn("ActorName", "Actor", 1)]);

    private static ReportDefinition CreateDefinition() =>
        ReportDefinition.Create(TenantId, "audit-log", "Audit Log Report", "A demo report", "Core.AuditLog", CreateTemplate(), ActorId);

    [Fact]
    public void Create_Should_CreateDraftDefinition()
    {
        var definition = CreateDefinition();

        definition.Code.Should().Be("AUDIT-LOG");
        definition.Status.Should().Be(ReportDefinitionStatus.Draft);
        definition.ProviderKey.Should().Be("Core.AuditLog");
        definition.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "ReportDefinitionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => ReportDefinition.Create(TenantId, "  ", "Name", null, "Core.AuditLog", CreateTemplate(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_CODE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_ProviderKeyMissing()
    {
        var act = () => ReportDefinition.Create(TenantId, "code", "Name", null, "  ", CreateTemplate(), ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_PROVIDER_KEY_REQUIRED");
    }

    [Fact]
    public void Update_Should_Throw_When_NotDraft()
    {
        var definition = CreateDefinition();
        definition.Activate(ActorId);

        var act = () => definition.Update("New Name", null, "Core.AuditLog", CreateTemplate(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void ReplaceParameters_Should_Throw_When_NotDraft()
    {
        var definition = CreateDefinition();
        definition.Activate(ActorId);

        var act = () => definition.ReplaceParameters([("moduleName", ReportParameterType.String, false, null)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_NOT_DRAFT");
    }

    [Fact]
    public void ReplaceParameters_Should_PopulateParameters()
    {
        var definition = CreateDefinition();

        definition.ReplaceParameters([("moduleName", ReportParameterType.String, false, "Reporting")], ActorId);

        definition.Parameters.Should().ContainSingle(p => p.Name == "moduleName" && p.DataType == ReportParameterType.String && p.DefaultValue == "Reporting");
    }

    [Fact]
    public void Activate_Should_Throw_When_NoTemplateColumns()
    {
        var definition = ReportDefinition.Create(TenantId, "code", "Name", null, "Core.AuditLog", new ReportTemplate([]), ActorId);

        var act = () => definition.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_NO_COLUMNS");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var definition = CreateDefinition();

        definition.Activate(ActorId);
        definition.Status.Should().Be(ReportDefinitionStatus.Active);

        definition.Deactivate(ActorId);
        definition.Status.Should().Be(ReportDefinitionStatus.Inactive);

        definition.Archive(ActorId);
        definition.Status.Should().Be(ReportDefinitionStatus.Archived);
        definition.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Deactivate_Should_Throw_When_NotActive()
    {
        var definition = CreateDefinition();

        var act = () => definition.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var definition = CreateDefinition();
        definition.Activate(ActorId);

        var act = () => definition.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Reactivate_Should_Succeed_FromInactive()
    {
        var definition = CreateDefinition();
        definition.Activate(ActorId);
        definition.Deactivate(ActorId);

        definition.Activate(ActorId);

        definition.Status.Should().Be(ReportDefinitionStatus.Active);
    }
}
