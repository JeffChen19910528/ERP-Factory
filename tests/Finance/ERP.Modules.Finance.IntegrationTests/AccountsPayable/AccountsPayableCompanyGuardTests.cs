using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

/// <summary>Cross-company isolation for SupplierInvoice/SupplierNote - mirrors GeneralLedgerCompanyGuardTests/
/// VoucherCompanyGuardTests exactly.</summary>
public class AccountsPayableCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static SupplierInvoice CreateInvoice(Guid companyId) =>
        SupplierInvoice.Create(
            Guid.NewGuid(), companyId, "INV-0001", Guid.NewGuid(), null, null, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15),
            new DateOnly(2026, 2, 14), "Test", [new SupplierInvoiceLineInput(Guid.NewGuid(), 100, null)], ActorId);

    private static SupplierNote CreateNote(Guid companyId) =>
        SupplierNote.Create(
            Guid.NewGuid(), companyId, "CN-0001", SupplierNoteType.Credit, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 20), "Test",
            [new SupplierNoteLineInput(Guid.NewGuid(), 30, null)], ActorId);

    [Fact]
    public void SupplierInvoice_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var invoice = CreateInvoice(Guid.NewGuid());

        var act = () => invoice.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void SupplierInvoice_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var invoice = CreateInvoice(companyId);

        var act = () => invoice.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void SupplierNote_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var note = CreateNote(Guid.NewGuid());

        var act = () => note.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void SupplierNote_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var note = CreateNote(companyId);

        var act = () => note.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
