using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;
using BankTransactionType = global::ERP.Modules.Finance.Domain.Bank.BankTransactionType;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Application.Bank.Commands.CreateBankTransfer;

/// <summary>A Bank Transfer between two of this Company's own Bank Accounts - creates a linked pair of Bank
/// Transactions (TransferOut on the Source, TransferIn on the Destination, sharing one TransferGroupId,
/// docs/specifications/usecases/finance/BankManagement.md, Business Rule 5) and Posts both immediately
/// through exactly one shared Voucher (Debit Destination's own LinkedGlAccountId / Credit Source's own
/// LinkedGlAccountId) - skipping Submit/Workflow approval entirely. A BankAccount<->BankAccount transfer only
/// - a Bank<->Cash Account transfer is out of scope this sprint (Business Rule 3).</summary>
public sealed record CreateBankTransferCommand(
    string TransactionNumber, Guid SourceBankAccountId, Guid DestinationBankAccountId, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankTransaction";
    public string Action => "CreateTransfer";
    public string? EntityId => null;
}

public sealed class CreateBankTransferCommandValidator : AbstractValidator<CreateBankTransferCommand>
{
    public CreateBankTransferCommandValidator()
    {
        RuleFor(x => x.TransactionNumber).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SourceBankAccountId).NotEmpty();
        RuleFor(x => x.DestinationBankAccountId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
        RuleFor(x => x).Must(x => x.SourceBankAccountId != x.DestinationBankAccountId)
            .WithMessage("Source and Destination Bank Accounts must be different.");
    }
}

public sealed class CreateBankTransferCommandHandler(
    IBankTransactionRepository bankTransactionRepository, IBankAccountRepository bankAccountRepository, IFiscalYearRepository fiscalYearRepository,
    IBankPeriodClosingRepository bankPeriodClosingRepository, BankPostingService postingService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBankTransferCommand, Guid>
{
    public async Task<Guid> Handle(CreateBankTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bank Transfer.");

        if (await bankTransactionRepository.ExistsWithNumberInCompanyAsync(companyId, request.TransactionNumber, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_TRANSACTION_NUMBER_ALREADY_EXISTS", $"Bank Transaction Number '{request.TransactionNumber}' already exists in this Company.");
        }

        var source = await bankAccountRepository.GetByIdAsync(request.SourceBankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.SourceBankAccountId);
        var destination = await bankAccountRepository.GetByIdAsync(request.DestinationBankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.DestinationBankAccountId);

        if (source.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankAccount", request.SourceBankAccountId);
        }

        if (destination.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankAccount", request.DestinationBankAccountId);
        }

        source.EnsurePostingAllowed();
        destination.EnsurePostingAllowed();

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        if (await bankPeriodClosingRepository.ExistsAsync(companyId, request.SourceBankAccountId, request.FiscalPeriodId, cancellationToken)
            || await bankPeriodClosingRepository.ExistsAsync(companyId, request.DestinationBankAccountId, request.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BANK_PERIOD_ALREADY_CLOSED", "The Source or Destination Bank Account's own Fiscal Period has already been Closed by a BankPeriodClosing.");
        }

        var transferGroupId = Guid.NewGuid();

        var transferOut = BankTransactionAggregate.Create(
            currentUser.TenantId, companyId, request.TransactionNumber, request.SourceBankAccountId, BankTransactionType.TransferOut,
            request.Amount, request.TransactionDate, request.FiscalPeriodId, request.Description, destination.LinkedGlAccountId,
            request.DestinationBankAccountId, transferGroupId, sourceReferenceType: null, sourceReferenceId: null, currentUser.UserId);

        var transferIn = BankTransactionAggregate.Create(
            currentUser.TenantId, companyId, $"{request.TransactionNumber}-IN", request.DestinationBankAccountId, BankTransactionType.TransferIn,
            request.Amount, request.TransactionDate, request.FiscalPeriodId, request.Description, source.LinkedGlAccountId,
            request.SourceBankAccountId, transferGroupId, sourceReferenceType: null, sourceReferenceId: null, currentUser.UserId);

        var voucherId = await postingService.PostTwoLineVoucherAsync(
            request.TransactionNumber, VoucherType.Contra, request.FiscalPeriodId, request.TransactionDate, request.Description,
            destination.LinkedGlAccountId, source.LinkedGlAccountId, request.Amount, currentUser.UserId, cancellationToken);

        transferOut.Post(voucherId, currentUser.UserId);
        transferIn.Post(voucherId, currentUser.UserId);

        bankTransactionRepository.Add(transferOut);
        bankTransactionRepository.Add(transferIn);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transferOut.Id;
    }
}
