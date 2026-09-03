using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class SupplierInvoiceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid PayableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly InvoiceDate = new(2026, 1, 15);
    private static readonly DateOnly DueDate = new(2026, 2, 14);

    private static SupplierInvoiceLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static SupplierInvoice CreateInvoice(string invoiceNumber = "INV-0001") =>
        SupplierInvoice.Create(
            TenantId, CompanyId, invoiceNumber, SupplierId, null, null, PayableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
            [Line(100), Line(50)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => SupplierInvoice.Create(
            TenantId, CompanyId, "INV-0001", SupplierId, null, null, PayableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test", [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_MINIMUM_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_DueDateBeforeInvoiceDate()
    {
        var act = () => SupplierInvoice.Create(
            TenantId, CompanyId, "INV-0001", SupplierId, null, null, PayableAccountId, FiscalPeriodId, InvoiceDate,
            InvoiceDate.AddDays(-1), "Test", [Line(100)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "AP_DUE_DATE_BEFORE_INVOICE_DATE");
    }

    [Fact]
    public void Create_Should_Throw_When_LineAmountNotPositive()
    {
        var act = () => SupplierInvoice.Create(
            TenantId, CompanyId, "INV-0001", SupplierId, null, null, PayableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
            [Line(0)], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_LINE_AMOUNT_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_And_ComputeTotalAmount()
    {
        var invoice = CreateInvoice();

        invoice.Status.Should().Be(SupplierInvoiceStatus.Draft);
        invoice.MatchStatus.Should().Be(SupplierInvoiceMatchStatus.NotMatched);
        invoice.TotalAmount.Should().Be(150);
        invoice.OutstandingAmount.Should().Be(150);
        invoice.PaymentStatus.Should().Be(SupplierInvoicePaymentStatus.Unpaid);
    }

    [Fact]
    public void RecordMatchResult_Should_SetMatchStatus_WhileDraft()
    {
        var invoice = CreateInvoice();

        invoice.RecordMatchResult(SupplierInvoiceMatchStatus.Matched, ActorId);

        invoice.MatchStatus.Should().Be(SupplierInvoiceMatchStatus.Matched);
    }

    [Fact]
    public void RecordMatchResult_Should_Throw_When_NotDraft()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);

        var act = () => invoice.RecordMatchResult(SupplierInvoiceMatchStatus.Variance, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var invoice = CreateInvoice();

        invoice.Submit(ActorId);

        invoice.Status.Should().Be(SupplierInvoiceStatus.PendingApproval);
    }

    [Fact]
    public void Approve_Should_SetVoucherId()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        var voucherId = Guid.NewGuid();

        invoice.Approve(voucherId, ActorId);

        invoice.Status.Should().Be(SupplierInvoiceStatus.Approved);
        invoice.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var invoice = CreateInvoice();

        var act = () => invoice.Approve(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_SetReason()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);

        invoice.Reject("Price mismatch.", ActorId);

        invoice.Status.Should().Be(SupplierInvoiceStatus.Rejected);
        invoice.RejectionReason.Should().Be("Price mismatch.");
    }

    [Theory]
    [InlineData(SupplierInvoiceStatus.Draft)]
    [InlineData(SupplierInvoiceStatus.Rejected)]
    public void Cancel_Should_Succeed_From_DraftOrRejected(SupplierInvoiceStatus status)
    {
        var invoice = CreateInvoice();
        if (status == SupplierInvoiceStatus.Rejected)
        {
            invoice.Submit(ActorId);
            invoice.Reject("Reason", ActorId);
        }

        invoice.Cancel(ActorId);

        invoice.Status.Should().Be(SupplierInvoiceStatus.Cancelled);
    }

    [Fact]
    public void Cancel_Should_Throw_When_Approved()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var act = () => invoice.Cancel(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_INVALID_TRANSITION");
    }

    [Fact]
    public void RecordPayment_Should_IncreasePaidAmount_And_UpdatePaymentStatus()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        invoice.RecordPayment(100, ActorId);

        invoice.PaidAmount.Should().Be(100);
        invoice.OutstandingAmount.Should().Be(50);
        invoice.PaymentStatus.Should().Be(SupplierInvoicePaymentStatus.PartiallyPaid);

        invoice.RecordPayment(50, ActorId);

        invoice.PaymentStatus.Should().Be(SupplierInvoicePaymentStatus.Paid);
        invoice.OutstandingAmount.Should().Be(0);
    }

    [Fact]
    public void RecordPayment_Should_Throw_When_ExceedsOutstanding()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var act = () => invoice.RecordPayment(200, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "AP_PAYMENT_EXCEEDS_OUTSTANDING");
    }

    [Fact]
    public void RecordPayment_Should_Throw_When_NotApproved()
    {
        var invoice = CreateInvoice();

        var act = () => invoice.RecordPayment(10, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVOICE_INVALID_TRANSITION");
    }
}
