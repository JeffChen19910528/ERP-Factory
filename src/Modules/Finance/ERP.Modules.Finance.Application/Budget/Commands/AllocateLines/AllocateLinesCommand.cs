using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Commands.AddBudgetLine;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.AllocateLines;

public sealed record AllocateLinesCommand(Guid BudgetDefinitionId, IReadOnlyList<BudgetLineRequest> Lines) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "AllocateLines";
    public string? EntityId => BudgetDefinitionId.ToString();
}

public sealed class AllocateLinesCommandValidator : AbstractValidator<AllocateLinesCommand>
{
    public AllocateLinesCommandValidator()
    {
        RuleFor(x => x.BudgetDefinitionId).NotEmpty();
        RuleFor(x => x.Lines).NotNull();
        RuleForEach(x => x.Lines).SetValidator(new BudgetLineRequestValidator());
    }
}

/// <summary>
/// Bulk add/replace of the current Draft Version's own Lines in a single call - an Application-layer
/// convenience over exactly the per-Line invariants AddBudgetLine already enforces, not a second domain
/// concept and not a second allocation aggregate (docs/specifications/usecases/finance/BudgetManagement.md,
/// Business Rule 4). Replacing the Line set of a Frozen Version is refused with BUDGET_VERSION_IS_FROZEN.
/// </summary>
public sealed class AllocateLinesCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IFiscalYearRepository fiscalYearRepository, BudgetLineValidation lineValidation,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<AllocateLinesCommand>
{
    public async Task Handle(AllocateLinesCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.BudgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.BudgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        var fiscalYear = await BudgetFiscalYearResolution.RequireInCompanyAsync(
            fiscalYearRepository, companyId, definition.FiscalYearId, cancellationToken);

        var inputs = await lineValidation.ValidateAndBuildAsync(companyId, fiscalYear, request.Lines, cancellationToken);

        definition.AllocateLines(inputs, currentUser.UserId);

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
