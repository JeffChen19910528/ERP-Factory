using ERP.Modules.Inventory.Domain.Batches;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;

namespace ERP.Modules.Inventory.UnitTests.Domain;

public class BatchTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid LotId = Guid.NewGuid();

    private static BatchAggregate CreateBatch(string batchNumber = "BATCH-1") =>
        BatchAggregate.Create(TenantId, CompanyId, ProductId, batchNumber, LotId, new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), "SUP-1", "remark", ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus()
    {
        var batch = CreateBatch();

        batch.Status.Should().Be(BatchStatus.Active);
        batch.BatchNumber.Should().Be("BATCH-1");
        batch.LotId.Should().Be(LotId);
        batch.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "BatchCreated");
    }

    [Fact]
    public void Create_Should_Succeed_WithNoLotId()
    {
        var batch = BatchAggregate.Create(TenantId, CompanyId, ProductId, "BATCH-NOLOT", null, null, null, null, null, ActorId);

        batch.LotId.Should().BeNull();
    }

    [Fact]
    public void Create_Should_Throw_When_BatchNumberMissing() =>
        FluentActions.Invoking(() => BatchAggregate.Create(TenantId, CompanyId, ProductId, " ", null, null, null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("BATCH_NUMBER_REQUIRED");

    [Fact]
    public void Create_Should_Throw_When_ProductMissing() =>
        FluentActions.Invoking(() => BatchAggregate.Create(TenantId, CompanyId, Guid.Empty, "BATCH-1", null, null, null, null, null, ActorId))
            .Should().Throw<DomainException>()
            .Which.ErrorCode.Should().Be("BATCH_PRODUCT_REQUIRED");

    [Fact]
    public void UpdateDetails_Should_OverwriteFields_IncludingLotId()
    {
        var batch = CreateBatch();
        var newLotId = Guid.NewGuid();

        batch.UpdateDetails(newLotId, new DateOnly(2026, 2, 1), new DateOnly(2027, 2, 1), "SUP-2", "updated", ActorId);

        batch.LotId.Should().Be(newLotId);
        batch.ManufacturingDate.Should().Be(new DateOnly(2026, 2, 1));
        batch.ExpirationDate.Should().Be(new DateOnly(2027, 2, 1));
        batch.SupplierBatchNumber.Should().Be("SUP-2");
        batch.Remark.Should().Be("updated");
    }

    [Fact]
    public void UpdateDetails_Should_AllowUnlinkingLot()
    {
        var batch = CreateBatch();

        batch.UpdateDetails(null, null, null, null, null, ActorId);

        batch.LotId.Should().BeNull();
    }

    [Fact]
    public void Quarantine_Then_Release_Should_RoundTrip()
    {
        var batch = CreateBatch();

        batch.Quarantine(ActorId);
        batch.Status.Should().Be(BatchStatus.Quarantined);
        batch.DomainEvents.Should().Contain(e => e.GetType().Name == "BatchQuarantined");

        batch.Release(ActorId);
        batch.Status.Should().Be(BatchStatus.Active);
        batch.DomainEvents.Should().Contain(e => e.GetType().Name == "BatchReleased");
    }

    [Fact]
    public void Quarantine_Should_Throw_When_NotActive()
    {
        var batch = CreateBatch();
        batch.Quarantine(ActorId);

        FluentActions.Invoking(() => batch.Quarantine(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("BATCH_INVALID_TRANSITION");
    }

    [Fact]
    public void Release_Should_Throw_When_NotQuarantined() =>
        FluentActions.Invoking(() => CreateBatch().Release(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("BATCH_INVALID_TRANSITION");

    [Theory]
    [InlineData(BatchStatus.Active)]
    [InlineData(BatchStatus.Quarantined)]
    public void Recall_Should_Succeed_From_ActiveOrQuarantined(BatchStatus status)
    {
        var batch = CreateBatch();
        if (status == BatchStatus.Quarantined)
        {
            batch.Quarantine(ActorId);
        }

        batch.Recall(ActorId);

        batch.Status.Should().Be(BatchStatus.Recalled);
        batch.DomainEvents.Should().Contain(e => e.GetType().Name == "BatchRecalled");
    }

    [Fact]
    public void Recall_Should_Throw_When_AlreadyRecalled()
    {
        var batch = CreateBatch();
        batch.Recall(ActorId);

        FluentActions.Invoking(() => batch.Recall(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("BATCH_INVALID_TRANSITION");
    }

    [Theory]
    [InlineData(BatchStatus.Active)]
    [InlineData(BatchStatus.Quarantined)]
    public void Expire_Should_Succeed_From_ActiveOrQuarantined(BatchStatus status)
    {
        var batch = CreateBatch();
        if (status == BatchStatus.Quarantined)
        {
            batch.Quarantine(ActorId);
        }

        batch.Expire(ActorId);

        batch.Status.Should().Be(BatchStatus.Expired);
        batch.DomainEvents.Should().Contain(e => e.GetType().Name == "BatchExpired");
    }

    [Theory]
    [InlineData(BatchStatus.Recalled)]
    [InlineData(BatchStatus.Expired)]
    public void Close_Should_Succeed_From_RecalledOrExpired(BatchStatus status)
    {
        var batch = CreateBatch();
        if (status == BatchStatus.Recalled)
        {
            batch.Recall(ActorId);
        }
        else
        {
            batch.Expire(ActorId);
        }

        batch.Close(ActorId);

        batch.Status.Should().Be(BatchStatus.Closed);
        batch.DomainEvents.Should().Contain(e => e.GetType().Name == "BatchClosed");
    }

    [Fact]
    public void Close_Should_Throw_When_Active() =>
        FluentActions.Invoking(() => CreateBatch().Close(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("BATCH_INVALID_TRANSITION");

    [Fact]
    public void Recall_Should_Throw_When_AlreadyClosed()
    {
        var batch = CreateBatch();
        batch.Recall(ActorId);
        batch.Close(ActorId);

        FluentActions.Invoking(() => batch.Recall(ActorId))
            .Should().Throw<BusinessRuleViolationException>()
            .Which.ErrorCode.Should().Be("BATCH_INVALID_TRANSITION");
    }
}
