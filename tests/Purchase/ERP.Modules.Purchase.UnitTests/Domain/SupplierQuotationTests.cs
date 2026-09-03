using ERP.Modules.Purchase.Domain.SupplierQuotations;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using SupplierQuotationAggregate = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.UnitTests.Domain;

public class SupplierQuotationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid RfqId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();
    private static readonly DateOnly AsOf = new(2026, 1, 1);
    private static readonly DateOnly FutureValidUntil = new(2026, 2, 1);

    private static SupplierQuotationLineInput[] OneLine() => [new SupplierQuotationLineInput(ProductId, 5m, 10m, 0m, null)];

    private static SupplierQuotationAggregate CreateQuotation(
        DateOnly? validUntil = null, SupplierQuotationLineInput[]? lines = null, Guid? previousId = null) =>
        SupplierQuotationAggregate.Create(
            TenantId, CompanyId, "sq-001", RfqId, SupplierId, CurrencyId, 1.0m, validUntil ?? FutureValidUntil, AsOf,
            7, "FOB", "Net 30", "remark", lines ?? OneLine(), ActorId, previousId);

    [Fact]
    public void Create_Should_CreateDraftSupplierQuotation()
    {
        var quotation = CreateQuotation();

        quotation.Code.Should().Be("SQ-001");
        quotation.Status.Should().Be(SupplierQuotationStatus.Draft);
        quotation.Lines.Should().ContainSingle(l => l.ProductId == ProductId && l.Quantity == 5m);
        quotation.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SupplierQuotationCreated");
    }

    [Fact]
    public void Create_Should_RaiseRevisionCreated_When_PreviousIdProvided()
    {
        var previousId = Guid.NewGuid();

        var quotation = CreateQuotation(previousId: previousId);

        quotation.PreviousSupplierQuotationId.Should().Be(previousId);
        quotation.DomainEvents.Should().Contain(e => e.GetType().Name == "SupplierQuotationRevisionCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_ValidUntilNotInFuture()
    {
        var act = () => CreateQuotation(validUntil: AsOf);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_VALID_UNTIL_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => CreateQuotation(lines: []);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_NO_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_DuplicateProduct()
    {
        SupplierQuotationLineInput[] lines =
        [
            new SupplierQuotationLineInput(ProductId, 1m, 10m, 0m, null),
            new SupplierQuotationLineInput(ProductId, 2m, 12m, 0m, null)
        ];

        var act = () => CreateQuotation(lines: lines);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_LINE_DUPLICATE");
    }

    [Fact]
    public void Submit_Should_TransitionToSubmitted()
    {
        var quotation = CreateQuotation();

        quotation.Submit(ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Submitted);
        quotation.DomainEvents.Should().Contain(e => e.GetType().Name == "SupplierQuotationSubmitted");
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);

        var act = () => quotation.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_NOT_EDITABLE");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotSubmitted()
    {
        var quotation = CreateQuotation();

        var act = () => quotation.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_INVALID_TRANSITION");
    }

    [Fact]
    public void Accept_Should_Throw_When_NotSubmitted()
    {
        var quotation = CreateQuotation();

        var act = () => quotation.Accept(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_INVALID_TRANSITION");
    }

    [Fact]
    public void Accept_Should_TransitionToAccepted()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);

        quotation.Accept(ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Accepted);
        quotation.DomainEvents.Should().Contain(e => e.GetType().Name == "SupplierQuotationAccepted");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);

        var act = () => quotation.Reject(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_REJECT_REASON_REQUIRED");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);

        quotation.Reject("Too expensive", ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Rejected);
        quotation.DomainEvents.Should().Contain(e => e.GetType().Name == "SupplierQuotationRejected");
    }

    [Theory]
    [InlineData(SupplierQuotationStatus.Draft)]
    [InlineData(SupplierQuotationStatus.Submitted)]
    public void Cancel_Should_Succeed_FromDraftOrSubmitted(SupplierQuotationStatus status)
    {
        var quotation = CreateQuotation();
        if (status == SupplierQuotationStatus.Submitted)
        {
            quotation.Submit(ActorId);
        }

        quotation.Cancel(ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Accepted()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);
        quotation.Accept(ActorId);

        var act = () => quotation.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_INVALID_TRANSITION");
    }

    [Fact]
    public void ApplyExpirationIfDue_Should_TransitionToExpired_When_PastValidUntil()
    {
        var quotation = CreateQuotation(validUntil: new DateOnly(2026, 1, 10));
        quotation.Submit(ActorId);

        quotation.ApplyExpirationIfDue(new DateOnly(2026, 1, 11), ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Expired);
        quotation.DomainEvents.Should().Contain(e => e.GetType().Name == "SupplierQuotationExpired");
    }

    [Fact]
    public void ApplyExpirationIfDue_Should_BeNoOp_When_Rejected()
    {
        var quotation = CreateQuotation(validUntil: new DateOnly(2026, 1, 10));
        quotation.Submit(ActorId);
        quotation.Reject("no", ActorId);

        quotation.ApplyExpirationIfDue(new DateOnly(2026, 1, 11), ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Rejected);
    }

    [Fact]
    public void MarkSupersededByRevision_Should_Throw_When_Draft()
    {
        var quotation = CreateQuotation();

        var act = () => quotation.MarkSupersededByRevision(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_QUOTATION_REVISION_INVALID_SOURCE");
    }

    [Fact]
    public void MarkSupersededByRevision_Should_CancelSubmittedQuotation()
    {
        var quotation = CreateQuotation();
        quotation.Submit(ActorId);

        quotation.MarkSupersededByRevision(ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Cancelled);
    }

    [Fact]
    public void MarkSupersededByRevision_Should_BeIdempotent_When_AlreadyCancelled()
    {
        var quotation = CreateQuotation();
        quotation.Cancel(ActorId);
        quotation.ClearDomainEvents();

        quotation.MarkSupersededByRevision(ActorId);

        quotation.Status.Should().Be(SupplierQuotationStatus.Cancelled);
        quotation.DomainEvents.Should().BeEmpty();
    }
}
