using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Domain;

public class ReportScheduleTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid DefinitionId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ReportSchedule CreateSchedule() =>
        ReportSchedule.Create(
            TenantId, DefinitionId, "Nightly audit report", "0 0 * * *",
            new Dictionary<string, string> { ["entityName"] = "AuditLog" },
            ReportOutputFormat.Excel, "ops@example.com", ActorId);

    [Fact]
    public void Create_Should_CreateActiveSchedule()
    {
        var schedule = CreateSchedule();

        schedule.Status.Should().Be(ReportScheduleStatus.Active);
        schedule.Parameters.Should().ContainSingle(p => p.Name == "entityName");
        schedule.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "ReportScheduleCreated");
    }

    [Theory]
    [InlineData("")]
    [InlineData("* *")]
    [InlineData("* * * * * * *")]
    public void Create_Should_Throw_When_CronExpressionInvalid(string cron)
    {
        var act = () => ReportSchedule.Create(TenantId, DefinitionId, "Name", cron, new Dictionary<string, string>(), ReportOutputFormat.Csv, "a@b.com", ActorId);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_Should_Throw_When_RecipientMissing()
    {
        var act = () => ReportSchedule.Create(TenantId, DefinitionId, "Name", "0 0 * * *", new Dictionary<string, string>(), ReportOutputFormat.Csv, " ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REPORT_SCHEDULE_RECIPIENT_REQUIRED");
    }

    [Fact]
    public void Pause_Should_TransitionToPaused()
    {
        var schedule = CreateSchedule();

        schedule.Pause(ActorId);

        schedule.Status.Should().Be(ReportScheduleStatus.Paused);
        schedule.DomainEvents.Should().Contain(e => e.GetType().Name == "ReportSchedulePaused");
    }

    [Fact]
    public void Pause_Should_Throw_When_AlreadyPaused()
    {
        var schedule = CreateSchedule();
        schedule.Pause(ActorId);

        var act = () => schedule.Pause(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_SCHEDULE_INVALID_TRANSITION");
    }

    [Fact]
    public void Resume_Should_TransitionBackToActive()
    {
        var schedule = CreateSchedule();
        schedule.Pause(ActorId);

        schedule.Resume(ActorId);

        schedule.Status.Should().Be(ReportScheduleStatus.Active);
    }

    [Fact]
    public void Update_Should_ReplaceParametersAndFields()
    {
        var schedule = CreateSchedule();

        schedule.Update("New Name", "0 6 * * *", new Dictionary<string, string> { ["moduleName"] = "Reporting" }, ReportOutputFormat.Pdf, "new@example.com", ActorId);

        schedule.Name.Should().Be("New Name");
        schedule.CronExpression.Should().Be("0 6 * * *");
        schedule.OutputFormat.Should().Be(ReportOutputFormat.Pdf);
        schedule.RecipientEmail.Should().Be("new@example.com");
        schedule.Parameters.Should().ContainSingle(p => p.Name == "moduleName");
    }

    [Fact]
    public void Delete_Should_SoftDelete()
    {
        var schedule = CreateSchedule();

        schedule.Delete(ActorId);

        schedule.IsDeleted.Should().BeTrue();
        schedule.DomainEvents.Should().Contain(e => e.GetType().Name == "ReportScheduleDeleted");
    }
}
