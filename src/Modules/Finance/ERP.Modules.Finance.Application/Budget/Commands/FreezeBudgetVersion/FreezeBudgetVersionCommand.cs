using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.FreezeBudgetVersion;

public sealed record FreezeBudgetVersionCommand(Guid BudgetDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "Freeze";
    public string? EntityId => BudgetDefinitionId.ToString();
}

public sealed class FreezeBudgetVersionCommandValidator : AbstractValidator<FreezeBudgetVersionCommand>
{
    public FreezeBudgetVersionCommandValidator() => RuleFor(x => x.BudgetDefinitionId).NotEmpty();
}

/// <summary>Moves the Definition's Approved current Version to Frozen, after which no Budget Line may be
/// added, changed or removed on it - this feature's own equivalent of a Fiscal Period lock. A Version that is
/// not Approved is refused with BUDGET_VERSION_NOT_APPROVED (docs/specifications/usecases/finance/
/// BudgetManagement.md, Business Rule 7).</summary>
public sealed class FreezeBudgetVersionCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<FreezeBudgetVersionCommand>
{
    public async Task Handle(FreezeBudgetVersionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.BudgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.BudgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);
        definition.FreezeCurrentVersion(currentUser.UserId);

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
