using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;
using CashTransactionType = global::ERP.Modules.Finance.Domain.Cash.CashTransactionType;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Cash.Commands.CreateCashTransfer;

/// <summary>A Cash Transfer between two of this Company's own Cash Accounts - creates a linked pair of Cash
/// Transactions (TransferOut on the Source, TransferIn on the Destination, sharing one TransferGroupId,
/// docs/specifications/usecases/finance/CashManagement.md, Business Rule 4) and Posts both immediately
/// through exactly one shared Voucher (Debit Destination's own LinkedGlAccountId / Credit Source's own
/// LinkedGlAccountId) - skipping Submit/Workflow approval entirely, since a Transfer only ever moves money
/// between this Company's own Cash Accounts, never externally, and a two-sided document has no single
/// natural Workflow approver the way a one-sided Receipt/Payment does. Each Cash Account's own
/// LinkedGlAccountId becomes the other side's own CounterpartAccountId - no separate GL Account input is
/// ever accepted for a Transfer.</summary>
public sealed record CreateCashTransferCommand(
    string TransactionNumber, Guid SourceCashAccountId, Guid DestinationCashAccountId, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashTransaction";
    public string Action => "CreateTransfer";
    public string? EntityId => null;
}

public sealed class CreateCashTransferCommandValidator : AbstractValidator<CreateCashTransferCommand>
{
    public CreateCashTransferCommandValidator()
    {
        RuleFor(x => x.TransactionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SourceCashAccountId).NotEmpty();
        RuleFor(x => x.DestinationCashAccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x).Must(x => x.SourceCashAccountId != x.DestinationCashAccountId)
            .WithMessage("Source and Destination Cash Accounts must be different.");
    }
}

public sealed class CreateCashTransferCommandHandler(
    ICashTransactionRepository cashTransactionRepository, ICashAccountRepository cashAccountRepository, IFiscalYearRepository fiscalYearRepository,
    ICashPeriodClosingRepository cashPeriodClosingRepository, CashPostingService postingService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCashTransferCommand, Guid>
{
    public async Task<Guid> Handle(CreateCashTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cash Transfer.");

        if (await cashTransactionRepository.ExistsWithNumberInCompanyAsync(companyId, request.TransactionNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_TRANSACTION_NUMBER_ALREADY_EXISTS", $"Cash Transaction Number '{request.TransactionNumber}' already exists in this Company.");
        }

        var source = await cashAccountRepository.GetByIdAsync(request.SourceCashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.SourceCashAccountId);
        var destination = await cashAccountRepository.GetByIdAsync(request.DestinationCashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.DestinationCashAccountId);

        if (source.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashAccount", request.SourceCashAccountId);
        }

        if (destination.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashAccount", request.DestinationCashAccountId);
        }

        source.EnsurePostingAllowed();
        destination.EnsurePostingAllowed();

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        if (await cashPeriodClosingRepository.ExistsAsync(companyId, request.SourceCashAccountId, request.FiscalPeriodId, cancellationToken)
            || await cashPeriodClosingRepository.ExistsAsync(companyId, request.DestinationCashAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "CASH_PERIOD_ALREADY_CLOSED", "The Source or Destination Cash Account's own Fiscal Period has already been Closed by a CashPeriodClosing.");
        }

        var transferGroupId = Guid.NewGuid();

        var transferOut = CashTransactionAggregate.Create(
            currentUser.TenantId, companyId, request.TransactionNumber, request.SourceCashAccountId, CashTransactionType.TransferOut,
            request.Amount, request.TransactionDate, request.FiscalPeriodId, request.Description, destination.LinkedGlAccountId,
            request.DestinationCashAccountId, transferGroupId, sourceReferenceType: null, sourceReferenceId: null, isIncrease: false,
            currentUser.UserId);

        var transferIn = CashTransactionAggregate.Create(
            currentUser.TenantId, companyId, $"{request.TransactionNumber}-IN", request.DestinationCashAccountId, CashTransactionType.TransferIn,
            request.Amount, request.TransactionDate, request.FiscalPeriodId, request.Description, source.LinkedGlAccountId,
            request.SourceCashAccountId, transferGroupId, sourceReferenceType: null, sourceReferenceId: null, isIncrease: true,
            currentUser.UserId);

        var voucherId = await postingService.PostTwoLineVoucherAsync(
            request.TransactionNumber, VoucherType.Contra, request.FiscalPeriodId, request.TransactionDate, request.Description,
            destination.LinkedGlAccountId, source.LinkedGlAccountId, request.Amount, currentUser.UserId, cancellationToken);

        transferOut.Post(voucherId, currentUser.UserId);
        transferIn.Post(voucherId, currentUser.UserId);

        cashTransactionRepository.Add(transferOut);
        cashTransactionRepository.Add(transferIn);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transferOut.Id;
    }
}
