using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetRevision;

public sealed record CreateBudgetRevisionCommand(Guid BudgetDefinitionId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "Revise";
    public string? EntityId => BudgetDefinitionId.ToString();
}

public sealed class CreateBudgetRevisionCommandValidator : AbstractValidator<CreateBudgetRevisionCommand>
{
    public CreateBudgetRevisionCommandValidator() => RuleFor(x => x.BudgetDefinitionId).NotEmpty();
}

/// <summary>
/// Supersede-and-replay, mirroring RFQ's own Revision mechanism exactly: the source Version becomes
/// Superseded (retained forever, IsCurrent = false), and a new Draft Version numbered VersionNumber + 1 is
/// created with CreatedFromVersionId set and its Lines deep-copied from the source unchanged, ready to be
/// edited and re-submitted (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 7).
/// Returns the new Version's own id. A Version that is neither Frozen nor Rejected is refused with
/// BUDGET_VERSION_NOT_FROZEN.
/// </summary>
public sealed class CreateBudgetRevisionCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateBudgetRevisionCommand, Guid>
{
    public async Task<Guid> Handle(CreateBudgetRevisionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.BudgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.BudgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        var revision = definition.CreateRevision(currentUser.UserId);

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return revision.Id;
    }
}
