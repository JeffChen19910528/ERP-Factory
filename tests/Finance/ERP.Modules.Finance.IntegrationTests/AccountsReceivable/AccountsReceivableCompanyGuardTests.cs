using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Domain.AccountsReceivable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsReceivable;

/// <summary>Cross-company isolation for CustomerInvoice/CustomerNote - mirrors
/// AccountsPayableCompanyGuardTests exactly.</summary>
public class AccountsReceivableCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CustomerInvoice CreateInvoice(Guid companyId) =>
        CustomerInvoice.Create(
            Guid.NewGuid(), companyId, "CINV-0001", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15),
            new DateOnly(2026, 2, 14), "Test", [new CustomerInvoiceLineInput(Guid.NewGuid(), 100, null)], ActorId);

    private static CustomerNote CreateNote(Guid companyId) =>
        CustomerNote.Create(
            Guid.NewGuid(), companyId, "CCN-0001", CustomerNoteType.Credit, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 20), "Test",
            [new CustomerNoteLineInput(Guid.NewGuid(), 30, null)], ActorId);

    [Fact]
    public void CustomerInvoice_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var invoice = CreateInvoice(Guid.NewGuid());

        var act = () => invoice.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void CustomerInvoice_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var invoice = CreateInvoice(companyId);

        var act = () => invoice.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void CustomerNote_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var note = CreateNote(Guid.NewGuid());

        var act = () => note.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void CustomerNote_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var note = CreateNote(companyId);

        var act = () => note.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
