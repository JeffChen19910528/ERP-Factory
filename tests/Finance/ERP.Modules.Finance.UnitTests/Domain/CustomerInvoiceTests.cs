using ERP.Modules.Finance.Domain.AccountsReceivable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CustomerInvoiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ReceivableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly InvoiceDate = new(2026, 1, 15);
    private static readonly DateOnly DueDate = new(2026, 2, 14);

    private static CustomerInvoiceLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static CustomerInvoice CreateInvoice(string invoiceNumber = "CINV-0001") =>
        CustomerInvoice.Create(
            TenantId, CompanyId, invoiceNumber, CustomerId, null, ReceivableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
            [Line(100), Line(50)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => CustomerInvoice.Create(
            TenantId, CompanyId, "CINV-0001", CustomerId, null, ReceivableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test", [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_MINIMUM_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_DueDateBeforeInvoiceDate()
    {
        var act = () => CustomerInvoice.Create(
            TenantId, CompanyId, "CINV-0001", CustomerId, null, ReceivableAccountId, FiscalPeriodId, InvoiceDate,
            InvoiceDate.AddDays(-1), "Test", [Line(100)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "AR_DUE_DATE_BEFORE_INVOICE_DATE");
    }

    [Fact]
    public void Create_Should_Throw_When_LineAmountNotPositive()
    {
        var act = () => CustomerInvoice.Create(
            TenantId, CompanyId, "CINV-0001", CustomerId, null, ReceivableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
            [Line(0)], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_LINE_AMOUNT_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_And_ComputeTotalAmount()
    {
        var invoice = CreateInvoice();

        invoice.Status.Should().Be(CustomerInvoiceStatus.Draft);
        invoice.MatchStatus.Should().Be(CustomerInvoiceMatchStatus.NotMatched);
        invoice.TotalAmount.Should().Be(150);
        invoice.OutstandingAmount.Should().Be(150);
        invoice.CollectionStatus.Should().Be(CustomerInvoiceCollectionStatus.Uncollected);
    }

    [Fact]
    public void RecordMatchResult_Should_SetMatchStatus_WhileDraft()
    {
        var invoice = CreateInvoice();

        invoice.RecordMatchResult(CustomerInvoiceMatchStatus.Matched, ActorId);

        invoice.MatchStatus.Should().Be(CustomerInvoiceMatchStatus.Matched);
    }

    [Fact]
    public void RecordMatchResult_Should_Throw_When_NotDraft()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);

        var act = () => invoice.RecordMatchResult(CustomerInvoiceMatchStatus.Variance, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var invoice = CreateInvoice();

        invoice.Submit(ActorId);

        invoice.Status.Should().Be(CustomerInvoiceStatus.PendingApproval);
    }

    [Fact]
    public void Approve_Should_SetVoucherId()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        var voucherId = Guid.NewGuid();

        invoice.Approve(voucherId, ActorId);

        invoice.Status.Should().Be(CustomerInvoiceStatus.Approved);
        invoice.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var invoice = CreateInvoice();

        var act = () => invoice.Approve(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_SetReason()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);

        invoice.Reject("Amount dispute.", ActorId);

        invoice.Status.Should().Be(CustomerInvoiceStatus.Rejected);
        invoice.RejectionReason.Should().Be("Amount dispute.");
    }

    [Theory]
    [InlineData(CustomerInvoiceStatus.Draft)]
    [InlineData(CustomerInvoiceStatus.Rejected)]
    public void Cancel_Should_Succeed_From_DraftOrRejected(CustomerInvoiceStatus status)
    {
        var invoice = CreateInvoice();
        if (status == CustomerInvoiceStatus.Rejected)
        {
            invoice.Submit(ActorId);
            invoice.Reject("Reason", ActorId);
        }

        invoice.Cancel(ActorId);

        invoice.Status.Should().Be(CustomerInvoiceStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Approved()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var act = () => invoice.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void RecordCollection_Should_IncreaseReceivedAmount_And_UpdateCollectionStatus()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        invoice.RecordCollection(100, ActorId);

        invoice.ReceivedAmount.Should().Be(100);
        invoice.OutstandingAmount.Should().Be(50);
        invoice.CollectionStatus.Should().Be(CustomerInvoiceCollectionStatus.PartiallyCollected);

        invoice.RecordCollection(50, ActorId);

        invoice.CollectionStatus.Should().Be(CustomerInvoiceCollectionStatus.Collected);
        invoice.OutstandingAmount.Should().Be(0);
    }

    [Fact]
    public void RecordCollection_Should_Throw_When_ExceedsOutstanding()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var act = () => invoice.RecordCollection(200, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "AR_COLLECTION_EXCEEDS_OUTSTANDING");
    }

    [Fact]
    public void RecordCollection_Should_Throw_When_NotApproved()
    {
        var invoice = CreateInvoice();

        var act = () => invoice.RecordCollection(10, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVOICE_INVALID_TRANSITION");
    }
}
