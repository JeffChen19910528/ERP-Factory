using ERP.Modules.ImportExport.Domain.ExportBatches;
using FluentAssertions;

namespace ERP.Modules.ImportExport.UnitTests.Domain;

public class ExportBatchTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ExportBatch CreateRequestedBatch(bool isAsync = false) =>
        ExportBatch.Request(TenantId, "Core.AuditLog", ActorId, "Alice", new Dictionary<string, string> { ["moduleName"] = "Sales" }, ExportFileFormat.Csv, isAsync, isAsync ? "Alice" : null, DateTimeOffset.UtcNow);

    [Fact]
    public void Request_Should_CreateBatch_InPendingStatus_WithParameters()
    {
        var batch = CreateRequestedBatch();

        batch.Status.Should().Be(ExportBatchStatus.Pending);
        batch.Parameters.Should().ContainSingle(p => p.Name == "moduleName" && p.Value == "Sales");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Request_Should_Throw_When_EntityKeyMissing(string entityKey)
    {
        var act = () => ExportBatch.Request(TenantId, entityKey, ActorId, "Alice", new Dictionary<string, string>(), ExportFileFormat.Csv, false, null, DateTimeOffset.UtcNow);
        act.Should().Throw<ERP.SharedKernel.Exceptions.DomainException>();
    }

    [Fact]
    public void Start_Should_TransitionToRunning()
    {
        var batch = CreateRequestedBatch();

        batch.Start();

        batch.Status.Should().Be(ExportBatchStatus.Running);
        batch.StartedAt.Should().NotBeNull();
    }

    [Fact]
    public void Start_Should_Throw_When_NotPending()
    {
        var batch = CreateRequestedBatch();
        batch.Start();

        var act = () => batch.Start();

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }

    [Fact]
    public void Complete_Should_TransitionToCompleted_AndStoreReference()
    {
        var batch = CreateRequestedBatch();
        batch.Start();

        batch.Complete("tenant/batch/file.csv");

        batch.Status.Should().Be(ExportBatchStatus.Completed);
        batch.ResultFileReference.Should().Be("tenant/batch/file.csv");
        batch.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void Complete_Should_Throw_When_NotRunning()
    {
        var batch = CreateRequestedBatch();

        var act = () => batch.Complete("ref");

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }

    [Fact]
    public void Fail_Should_TransitionToFailed_FromPendingOrRunning()
    {
        var batch = CreateRequestedBatch();

        batch.Fail("provider not found");

        batch.Status.Should().Be(ExportBatchStatus.Failed);
        batch.ErrorMessage.Should().Be("provider not found");
    }

    [Fact]
    public void Fail_Should_Throw_When_AlreadyCompleted()
    {
        var batch = CreateRequestedBatch();
        batch.Start();
        batch.Complete("ref");

        var act = () => batch.Fail("too late");

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }
}
