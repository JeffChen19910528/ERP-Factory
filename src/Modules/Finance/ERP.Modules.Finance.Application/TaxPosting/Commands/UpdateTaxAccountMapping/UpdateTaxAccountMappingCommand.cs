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

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.UpdateTaxAccountMapping;

public sealed record UpdateTaxAccountMappingCommand(Guid Id, Guid AccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxAccountMapping";
    public string Action => "Update";
    public string? EntityId => Id.ToString();
}

public sealed class UpdateTaxAccountMappingCommandValidator : AbstractValidator<UpdateTaxAccountMappingCommand>
{
    public UpdateTaxAccountMappingCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
    }
}

public sealed class UpdateTaxAccountMappingCommandHandler(
    ITaxAccountMappingRepository mappingRepository, IAccountRepository accountRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateTaxAccountMappingCommand>
{
    public async Task Handle(UpdateTaxAccountMappingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to update a Tax Account Mapping.");

        var mapping = await mappingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("TaxAccountMapping", request.Id);
        mapping.EnsureBelongsToCompany(companyId);

        await TaxAccountValidation.ValidateAccountAsync(accountRepository, companyId, request.AccountId, cancellationToken);

        mapping.UpdateAccount(request.AccountId, currentUser.UserId);
        mappingRepository.Update(mapping);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
