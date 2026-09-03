using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Domain;

public class ReportExecutionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid DefinitionId = Guid.NewGuid();
    private static readonly Guid RequesterId = Guid.NewGuid();

    private static ReportExecution CreateExecution(bool isScheduled = false, string? recipient = null) =>
        ReportExecution.Request(
            TenantId, DefinitionId, RequesterId, "Alice",
            new Dictionary<string, string> { ["entityName"] = "AuditLog" },
            ReportOutputFormat.Csv, isScheduled, recipient, DateTimeOffset.UtcNow);

    [Fact]
    public void Request_Should_CreatePendingExecution()
    {
        var execution = CreateExecution();

        execution.Status.Should().Be(ReportExecutionStatus.Pending);
        execution.Parameters.Should().ContainSingle(p => p.Name == "entityName" && p.Value == "AuditLog");
        execution.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "ReportExecutionRequested");
    }

    [Fact]
    public void Start_Should_Throw_When_NotPending()
    {
        var execution = CreateExecution();
        execution.Start();

        var act = execution.Start;

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Complete_Should_Throw_When_NotRunning()
    {
        var execution = CreateExecution();

        var act = () => execution.Complete("some/reference");

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Complete_Should_Throw_When_ReferenceMissing()
    {
        var execution = CreateExecution();
        execution.Start();

        var act = () => execution.Complete(" ");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_RESULT_REFERENCE_REQUIRED");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionToCompleted()
    {
        var execution = CreateExecution(isScheduled: true, recipient: "alice@example.com");

        execution.Start();
        execution.Status.Should().Be(ReportExecutionStatus.Running);
        execution.StartedAt.Should().NotBeNull();

        execution.Complete("tenant/exec-1");
        execution.Status.Should().Be(ReportExecutionStatus.Completed);
        execution.ResultFileReference.Should().Be("tenant/exec-1");
        execution.CompletedAt.Should().NotBeNull();
        execution.DomainEvents.Should().Contain(e => e.GetType().Name == "ReportExecutionCompleted");
    }

    [Fact]
    public void Fail_Should_TransitionToFailed_FromRunning()
    {
        var execution = CreateExecution();
        execution.Start();

        execution.Fail("Provider unavailable");

        execution.Status.Should().Be(ReportExecutionStatus.Failed);
        execution.ErrorMessage.Should().Be("Provider unavailable");
        execution.DomainEvents.Should().Contain(e => e.GetType().Name == "ReportExecutionFailed");
    }

    [Fact]
    public void Fail_Should_TransitionToFailed_FromPending()
    {
        var execution = CreateExecution();

        execution.Fail("Definition was archived mid-flight");

        execution.Status.Should().Be(ReportExecutionStatus.Failed);
    }

    [Fact]
    public void Fail_Should_Throw_When_AlreadyCompleted()
    {
        var execution = CreateExecution();
        execution.Start();
        execution.Complete("ref");

        var act = () => execution.Fail("too late");

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Request_Should_Throw_When_RequesterNameMissing()
    {
        var act = () => ReportExecution.Request(
            TenantId, DefinitionId, RequesterId, " ", new Dictionary<string, string>(),
            ReportOutputFormat.Pdf, false, null, DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_REQUESTER_REQUIRED");
    }
}
