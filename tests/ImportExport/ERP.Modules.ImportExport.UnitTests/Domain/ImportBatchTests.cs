using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.ImportExport.Domain.ImportBatches.Events;
using FluentAssertions;

namespace ERP.Modules.ImportExport.UnitTests.Domain;

public class ImportBatchTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static ImportBatch CreateUploadedBatch() =>
        ImportBatch.Upload(Guid.NewGuid(), TenantId, "Core.RolePermissionAssignment", "abc/def/upload.csv", "roles.csv", ImportFileFormat.Csv, ActorId, "Alice", DateTimeOffset.UtcNow);

    [Fact]
    public void Upload_Should_CreateBatch_InUploadedStatus()
    {
        var batch = CreateUploadedBatch();

        batch.Status.Should().Be(ImportBatchStatus.Uploaded);
        batch.DomainEvents.Should().ContainSingle(e => e is ImportBatchUploaded);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Upload_Should_Throw_When_EntityKeyMissing(string entityKey)
    {
        var act = () => ImportBatch.Upload(Guid.NewGuid(), TenantId, entityKey, "ref", "file.csv", ImportFileFormat.Csv, ActorId, "Alice", DateTimeOffset.UtcNow);
        act.Should().Throw<ERP.SharedKernel.Exceptions.DomainException>();
    }

    [Fact]
    public void MarkValidated_Should_TransitionToValidated_AndRecordCounts()
    {
        var batch = CreateUploadedBatch();

        batch.MarkValidated(10, 8, 2, "{}", DateTimeOffset.UtcNow);

        batch.Status.Should().Be(ImportBatchStatus.Validated);
        batch.TotalRowCount.Should().Be(10);
        batch.ValidRowCount.Should().Be(8);
        batch.InvalidRowCount.Should().Be(2);
    }

    [Fact]
    public void MarkValidated_Should_Throw_When_NotUploaded()
    {
        var batch = CreateUploadedBatch();
        batch.MarkValidated(1, 1, 0, "{}", DateTimeOffset.UtcNow);

        var act = () => batch.MarkValidated(1, 1, 0, "{}", DateTimeOffset.UtcNow);

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }

    [Fact]
    public void FailValidation_Should_TransitionToFailed()
    {
        var batch = CreateUploadedBatch();

        batch.FailValidation("Missing required column");

        batch.Status.Should().Be(ImportBatchStatus.Failed);
        batch.ErrorMessage.Should().Be("Missing required column");
    }

    [Fact]
    public void Commit_Should_Throw_When_NotValidated()
    {
        var batch = CreateUploadedBatch();

        var act = () => batch.Commit([], isAsync: false, DateTimeOffset.UtcNow);

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }

    [Fact]
    public void Commit_Should_RecordRowLedger_AndCommittedFailedCounts()
    {
        var batch = CreateUploadedBatch();
        batch.MarkValidated(3, 3, 0, "{}", DateTimeOffset.UtcNow);

        batch.Commit(
        [
            (1, ImportRowOperation.Created, "role1:perm1", null),
            (2, ImportRowOperation.Created, "role1:perm2", null),
            (3, ImportRowOperation.Failed, null, "Role does not exist")
        ], isAsync: false, DateTimeOffset.UtcNow);

        batch.Status.Should().Be(ImportBatchStatus.Committed);
        batch.CommittedRowCount.Should().Be(2);
        batch.FailedRowCount.Should().Be(1);
        batch.Rows.Should().HaveCount(3);
    }

    [Fact]
    public void RollBack_Should_Throw_When_NotCommitted()
    {
        var batch = CreateUploadedBatch();

        var act = () => batch.RollBack([1], DateTimeOffset.UtcNow);

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
    }

    [Fact]
    public void RollBack_Should_MarkOnlyCreatedRows_AsRolledBack()
    {
        var batch = CreateUploadedBatch();
        batch.MarkValidated(2, 2, 0, "{}", DateTimeOffset.UtcNow);
        batch.Commit(
        [
            (1, ImportRowOperation.Created, "role1:perm1", null),
            (2, ImportRowOperation.Failed, null, "error")
        ], isAsync: false, DateTimeOffset.UtcNow);

        batch.RollBack([1], DateTimeOffset.UtcNow);

        batch.Status.Should().Be(ImportBatchStatus.RolledBack);
        batch.Rows.Single(r => r.RowNumber == 1).IsRolledBack.Should().BeTrue();
        batch.Rows.Single(r => r.RowNumber == 2).IsRolledBack.Should().BeFalse();
    }

    [Fact]
    public void RollBack_Should_Throw_When_NoCreatedRowsExist()
    {
        var batch = CreateUploadedBatch();
        batch.MarkValidated(1, 1, 0, "{}", DateTimeOffset.UtcNow);
        batch.Commit([(1, ImportRowOperation.Failed, null, "error")], isAsync: false, DateTimeOffset.UtcNow);

        var act = () => batch.RollBack([], DateTimeOffset.UtcNow);

        act.Should().Throw<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>()
            .WithMessage("*rollback*");
    }

    [Fact]
    public void GetReversibleRows_Should_ExcludeAlreadyRolledBackRows()
    {
        var batch = CreateUploadedBatch();
        batch.MarkValidated(1, 1, 0, "{}", DateTimeOffset.UtcNow);
        batch.Commit([(1, ImportRowOperation.Created, "x", null)], isAsync: false, DateTimeOffset.UtcNow);

        batch.GetReversibleRows().Should().HaveCount(1);

        batch.RollBack([1], DateTimeOffset.UtcNow);

        batch.GetReversibleRows().Should().BeEmpty();
    }
}
