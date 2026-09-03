using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Commands.ReverseJournalEntry;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;

/// <summary>Creates and Posts a new reversing Voucher, reversing the original's own JournalEntry through the
/// pre-existing ReverseJournalEntryCommand (General Ledger's own reversal mechanism, unchanged), then marks
/// the original Reversed - never mutates or deletes the original Voucher (docs/specifications/usecases/
/// finance/Voucher.md, Business Rule 7).</summary>
public sealed record ReverseVoucherCommand(Guid Id, DateOnly ReversalPostingDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Voucher";
    public string Action => "Reverse";
    public string? EntityId => Id.ToString();
}

public sealed class ReverseVoucherCommandValidator : AbstractValidator<ReverseVoucherCommand>
{
    public ReverseVoucherCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class ReverseVoucherCommandHandler(
    IVoucherRepository voucherRepository, IFiscalYearRepository fiscalYearRepository, ISender sender, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReverseVoucherCommand, Guid>
{
    public async Task<Guid> Handle(ReverseVoucherCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var original = await voucherRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("Voucher", request.Id);

        original.EnsureBelongsToCompany(companyId);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, original.FiscalPeriodId, cancellationToken);

        var reversal = original.CreateReversal(original.FiscalPeriodId, request.ReversalPostingDate, currentUser.UserId);
        voucherRepository.Add(reversal);

        var reversalJournalEntryId = await sender.Send(
            new ReverseJournalEntryCommand(original.JournalEntryId!.Value, request.ReversalPostingDate), cancellationToken);

        reversal.Post(reversalJournalEntryId, currentUser.UserId);

        original.MarkReversed(reversal.Id, currentUser.UserId);
        voucherRepository.Update(original);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reversal.Id;
    }
}
