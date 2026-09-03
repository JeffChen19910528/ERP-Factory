using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;

public sealed record CreateVoucherCommand(
    string VoucherNumber, VoucherType VoucherType, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<VoucherLineRequest> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Voucher";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateVoucherCommandValidator : AbstractValidator<CreateVoucherCommand>
{
    public CreateVoucherCommandValidator()
    {
        RuleFor(x => x.VoucherNumber).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x.Lines).Must(l => l.Count >= 2).WithMessage("A Voucher requires at least 2 Lines.");
    }
}

public sealed class CreateVoucherCommandHandler(
    IVoucherRepository voucherRepository, IFiscalYearRepository fiscalYearRepository, IAccountRepository accountRepository,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreateVoucherCommand, Guid>
{
    public async Task<Guid> Handle(CreateVoucherCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Voucher.");

        if (await voucherRepository.ExistsWithNumberInCompanyAsync(companyId, request.VoucherNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "VOUCHER_NUMBER_ALREADY_EXISTS", $"Voucher Number '{request.VoucherNumber}' already exists in this Company.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var lineInputs = await VoucherLineAccountValidation.ValidateAndBuildAsync(accountRepository, companyId, request.Lines, cancellationToken);

        var voucher = VoucherAggregate.Create(
            currentUser.TenantId, companyId, request.VoucherNumber, request.VoucherType, request.FiscalPeriodId, request.PostingDate,
            request.Description, lineInputs, currentUser.UserId);

        voucherRepository.Add(voucher);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return voucher.Id;
    }
}
