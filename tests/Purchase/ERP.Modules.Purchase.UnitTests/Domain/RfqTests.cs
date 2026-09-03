using ERP.Modules.Purchase.Domain.Rfqs;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class RfqTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid PurchaseRequestId = Guid.NewGuid();
    private static readonly DateOnly AsOf = new(2026, 1, 1);
    private static readonly DateOnly FutureExpiration = new(2026, 2, 1);

    private static RfqLineInput[] OneLine() => [new RfqLineInput(ProductId, "Widgets", 5m, WarehouseId)];

    private static RfqAggregate CreateRfq(DateOnly? expirationDate = null, RfqLineInput[]? lines = null, Guid? previousRfqId = null) =>
        RfqAggregate.Create(
            TenantId, CompanyId, "rfq-001", expirationDate ?? FutureExpiration, AsOf, "remark",
            [PurchaseRequestId], lines ?? OneLine(), ActorId, previousRfqId);

    [Fact]
    public void Create_Should_CreateDraftRfq()
    {
        var rfq = CreateRfq();

        rfq.Code.Should().Be("RFQ-001");
        rfq.Status.Should().Be(RfqStatus.Draft);
        rfq.Lines.Should().ContainSingle(l => l.ProductId == ProductId && l.Quantity == 5m);
        rfq.SourceRequests.Should().ContainSingle(s => s.PurchaseRequestId == PurchaseRequestId);
        rfq.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "RfqCreated");
    }

    [Fact]
    public void Create_Should_RaiseRevisionCreated_When_PreviousRfqIdProvided()
    {
        var previousId = Guid.NewGuid();

        var rfq = CreateRfq(previousRfqId: previousId);

        rfq.PreviousRfqId.Should().Be(previousId);
        rfq.DomainEvents.Should().Contain(e => e.GetType().Name == "RfqRevisionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_ExpirationDateNotInFuture()
    {
        var act = () => CreateRfq(expirationDate: AsOf);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RFQ_EXPIRATION_DATE_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => CreateRfq(lines: []);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_NO_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_DuplicateProductWarehousePair()
    {
        RfqLineInput[] lines =
        [
            new RfqLineInput(ProductId, "A", 1m, WarehouseId),
            new RfqLineInput(ProductId, "B", 2m, WarehouseId)
        ];

        var act = () => CreateRfq(lines: lines);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_LINE_DUPLICATE");
    }

    [Fact]
    public void Create_Should_Throw_When_NoSourcePurchaseRequests()
    {
        var act = () => RfqAggregate.Create(TenantId, CompanyId, "rfq-001", FutureExpiration, AsOf, null, [], OneLine(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_SOURCE_REQUEST_REQUIRED");
    }

    [Fact]
    public void InviteSupplier_Should_AddInvitation()
    {
        var rfq = CreateRfq();
        var supplierId = Guid.NewGuid();

        rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);

        rfq.Suppliers.Should().ContainSingle(s => s.SupplierId == supplierId);
        rfq.DomainEvents.Should().Contain(e => e.GetType().Name == "RfqSupplierInvited");
    }

    [Fact]
    public void InviteSupplier_Should_Throw_When_Duplicate()
    {
        var rfq = CreateRfq();
        var supplierId = Guid.NewGuid();
        rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);

        var act = () => rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_SUPPLIER_ALREADY_INVITED");
    }

    [Fact]
    public void InviteSupplier_Should_Throw_When_NotDraft()
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);

        var act = () => rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_NOT_EDITABLE");
    }

    [Fact]
    public void RemoveSupplier_Should_RemoveInvitation()
    {
        var rfq = CreateRfq();
        var supplierId = Guid.NewGuid();
        rfq.InviteSupplier(supplierId, DateTimeOffset.UtcNow, ActorId);

        rfq.RemoveSupplier(supplierId, ActorId);

        rfq.Suppliers.Should().BeEmpty();
    }

    [Fact]
    public void RemoveSupplier_Should_Throw_When_NotInvited()
    {
        var rfq = CreateRfq();

        var act = () => rfq.RemoveSupplier(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_SUPPLIER_NOT_INVITED");
    }

    [Fact]
    public void Send_Should_Throw_When_NoSuppliers()
    {
        var rfq = CreateRfq();

        var act = () => rfq.Send(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_NO_SUPPLIERS");
    }

    [Fact]
    public void Send_Should_TransitionToSent()
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);

        rfq.Send(ActorId);

        rfq.Status.Should().Be(RfqStatus.Sent);
        rfq.DomainEvents.Should().Contain(e => e.GetType().Name == "RfqSent");
    }

    [Fact]
    public void Close_Should_Throw_When_NotSent()
    {
        var rfq = CreateRfq();

        var act = () => rfq.Close(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_INVALID_TRANSITION");
    }

    [Fact]
    public void Close_Should_TransitionToClosed_When_Sent()
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);

        rfq.Close(ActorId);

        rfq.Status.Should().Be(RfqStatus.Closed);
    }

    [Theory]
    [InlineData(RfqStatus.Draft)]
    [InlineData(RfqStatus.Sent)]
    public void Cancel_Should_Succeed_FromDraftOrSent(RfqStatus status)
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        if (status == RfqStatus.Sent)
        {
            rfq.Send(ActorId);
        }

        rfq.Cancel(ActorId);

        rfq.Status.Should().Be(RfqStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Closed()
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);
        rfq.Close(ActorId);

        var act = () => rfq.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_INVALID_TRANSITION");
    }

    [Fact]
    public void ApplyExpirationIfDue_Should_TransitionToExpired_When_SentAndPastExpiration()
    {
        var rfq = CreateRfq(expirationDate: new DateOnly(2026, 1, 10));
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);

        rfq.ApplyExpirationIfDue(new DateOnly(2026, 1, 11), ActorId);

        rfq.Status.Should().Be(RfqStatus.Expired);
        rfq.DomainEvents.Should().Contain(e => e.GetType().Name == "RfqExpired");
    }

    [Fact]
    public void ApplyExpirationIfDue_Should_BeNoOp_When_NotYetExpired()
    {
        var rfq = CreateRfq(expirationDate: new DateOnly(2026, 1, 10));
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);

        rfq.ApplyExpirationIfDue(new DateOnly(2026, 1, 9), ActorId);

        rfq.Status.Should().Be(RfqStatus.Sent);
    }

    [Fact]
    public void ApplyExpirationIfDue_Should_BeNoOp_When_Draft()
    {
        var rfq = CreateRfq(expirationDate: new DateOnly(2026, 1, 10));

        rfq.ApplyExpirationIfDue(new DateOnly(2026, 1, 11), ActorId);

        rfq.Status.Should().Be(RfqStatus.Draft);
    }

    [Fact]
    public void MarkSupersededByRevision_Should_Throw_When_Draft()
    {
        var rfq = CreateRfq();

        var act = () => rfq.MarkSupersededByRevision(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RFQ_REVISION_INVALID_SOURCE");
    }

    [Fact]
    public void MarkSupersededByRevision_Should_CancelSentRfq()
    {
        var rfq = CreateRfq();
        rfq.InviteSupplier(Guid.NewGuid(), DateTimeOffset.UtcNow, ActorId);
        rfq.Send(ActorId);

        rfq.MarkSupersededByRevision(ActorId);

        rfq.Status.Should().Be(RfqStatus.Cancelled);
        rfq.DomainEvents.Should().Contain(e => e.GetType().Name == "RfqCancelled");
    }

    [Fact]
    public void MarkSupersededByRevision_Should_BeIdempotent_When_AlreadyCancelled()
    {
        var rfq = CreateRfq();
        rfq.Cancel(ActorId);
        rfq.ClearDomainEvents();

        rfq.MarkSupersededByRevision(ActorId);

        rfq.Status.Should().Be(RfqStatus.Cancelled);
        rfq.DomainEvents.Should().BeEmpty();
    }
}
