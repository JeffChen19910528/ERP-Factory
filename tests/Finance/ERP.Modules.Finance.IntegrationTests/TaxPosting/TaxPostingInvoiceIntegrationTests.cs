using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;
using CustomerInvoiceLineInput = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceLineInput;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;
using SupplierInvoiceLineInput = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceLineInput;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;

namespace ERP.Modules.Finance.IntegrationTests.TaxPosting;

/// <summary>
/// AP/AR integration: approving a Supplier/Customer Invoice with a taxed Line automatically creates and Posts
/// the corresponding Tax Posting, entirely through the DomainEventNotification&lt;...Approved&gt; wiring - no
/// direct call from AP/AR into Tax Posting's own command handlers.
/// </summary>
public class TaxPostingInvoiceIntegrationTests : TaxPostingIntegrationTestBase
{
    [Fact]
    public async Task SupplierInvoiceApproved_Should_AutomaticallyPost_InputTax_ForTaxedLine()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var invoice = SupplierInvoiceAggregate.Create(
            TenantId, CompanyId, "SI-0001", Guid.NewGuid(), null, null, fixture.PayableAccountId, fixture.FirstPeriodId, PostingDate,
            PostingDate.AddDays(30), "Office supplies",
            [new SupplierInvoiceLineInput(fixture.ExpenseAccountId, 720m, "Supplies", TaxProfileId)], ActorId);
        invoice.Submit(ActorId);
        invoice.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        invoiceRepository.Add(invoice);
        await unitOfWork.SaveChangesAsync();

        var lineId = invoice.Lines.Single().Id;
        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var expectedKey = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting.BuildIdempotencyKey(TaxPostingSourceTypes.SupplierInvoice, lineId);
        var posting = await postingRepository.GetPostedByIdempotencyKeyAsync(CompanyId, expectedKey);

        posting.Should().NotBeNull();
        posting!.Status.Should().Be(TaxPostingStatus.Posted);
        posting.TaxAmount.Should().Be(72m);
        posting.TaxAccountId.Should().Be(fixture.InputTaxAccountId);
    }

    [Fact]
    public async Task CustomerInvoiceApproved_Should_AutomaticallyPost_OutputTax_ForTaxedLine()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var invoice = CustomerInvoiceAggregate.Create(
            TenantId, CompanyId, "CI-0001", Guid.NewGuid(), null, fixture.ReceivableAccountId, fixture.FirstPeriodId, PostingDate,
            PostingDate.AddDays(30), "Consulting services",
            [new CustomerInvoiceLineInput(fixture.RevenueAccountId, 500m, "Services", TaxProfileId)], ActorId);
        invoice.Submit(ActorId);
        invoice.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ICustomerInvoiceRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        invoiceRepository.Add(invoice);
        await unitOfWork.SaveChangesAsync();

        var lineId = invoice.Lines.Single().Id;
        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var expectedKey = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting.BuildIdempotencyKey(TaxPostingSourceTypes.CustomerInvoice, lineId);
        var posting = await postingRepository.GetPostedByIdempotencyKeyAsync(CompanyId, expectedKey);

        posting.Should().NotBeNull();
        posting!.Status.Should().Be(TaxPostingStatus.Posted);
        posting.TaxAmount.Should().Be(50m);
        posting.TaxAccountId.Should().Be(fixture.OutputTaxAccountId);
    }
}
