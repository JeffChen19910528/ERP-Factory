using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.CreateTaxAccountMapping;

/// <summary>Configures the GL Account a Tax Profile's Input (tax-receivable) or Output (tax-payable) side
/// posts to - Finance-owned configuration only, never a duplicate of Tax master data
/// (docs/specifications/usecases/finance/TaxPosting.md).</summary>
public sealed record CreateTaxAccountMappingCommand(Guid TaxProfileId, TaxDirection Direction, Guid AccountId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxAccountMapping";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateTaxAccountMappingCommandValidator : AbstractValidator<CreateTaxAccountMappingCommand>
{
    public CreateTaxAccountMappingCommandValidator()
    {
        RuleFor(x => x.TaxProfileId).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
    }
}

public sealed class CreateTaxAccountMappingCommandHandler(
    ITaxAccountMappingRepository mappingRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateTaxAccountMappingCommand, Guid>
{
    public async Task<Guid> Handle(CreateTaxAccountMappingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Tax Account Mapping.");

        await TaxAccountValidation.ValidateAccountAsync(accountRepository, companyId, request.AccountId, cancellationToken);

        if (await mappingRepository.ExistsAsync(companyId, request.TaxProfileId, request.Direction, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "TAX_ACCOUNT_MAPPING_ALREADY_EXISTS",
                $"A {request.Direction} Tax Account Mapping already exists for this Tax Profile in this Company.");
        }

        var mapping = TaxAccountMappingAggregate.Create(
            currentUser.TenantId, companyId, request.TaxProfileId, request.Direction, request.AccountId, currentUser.UserId);

        mappingRepository.Add(mapping);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapping.Id;
    }
}
