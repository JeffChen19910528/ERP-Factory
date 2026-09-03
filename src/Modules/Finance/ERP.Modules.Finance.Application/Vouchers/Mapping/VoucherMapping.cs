using ERP.Modules.Finance.Application.Vouchers.Dtos;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;

namespace ERP.Modules.Finance.Application.Vouchers.Mapping;

public static class VoucherMapping
{
    public static VoucherDto ToDto(this VoucherAggregate voucher) =>
        new(
            voucher.Id, voucher.VoucherNumber, voucher.VoucherType.ToString(), voucher.FiscalPeriodId, voucher.PostingDate, voucher.Description,
            voucher.SourceReferenceType, voucher.SourceReferenceId, voucher.Status.ToString(), voucher.WorkflowInstanceId, voucher.JournalEntryId,
            voucher.RejectionReason, voucher.TotalDebit, voucher.TotalCredit,
            voucher.Lines.Select(l => new VoucherLineDto(l.Id, l.AccountId, l.DebitAmount, l.CreditAmount, l.CurrencyId, l.Description)).ToList());
}
