using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;
using BudgetScenario = global::ERP.Modules.Finance.Domain.Budget.BudgetScenario;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetDefinition;

public sealed record CreateBudgetDefinitionCommand(
    string Name, Guid FiscalYearId, BudgetScenario Scenario, string? Description) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBudgetDefinitionCommandValidator : AbstractValidator<CreateBudgetDefinitionCommand>
{
    private const int NameMaxLength = 200;
    private const int DescriptionMaxLength = 1000;

    public CreateBudgetDefinitionCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(NameMaxLength);
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.Scenario).IsInEnum();
        RuleFor(x => x.Description).MaximumLength(DescriptionMaxLength);
    }
}

/// <summary>Requires an existing, Open Fiscal Year in the caller's own Company and creates Version 1 as Draft
/// with zero Lines - Lines are added afterwards through AddBudgetLine/AllocateLines
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 5).</summary>
public sealed class CreateBudgetDefinitionCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBudgetDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateBudgetDefinitionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Budget Definition.");

        await BudgetFiscalYearResolution.RequireOpenInCompanyAsync(fiscalYearRepository, companyId, request.FiscalYearId, cancellationToken);

        if (await budgetDefinitionRepository.ExistsWithNameInCompanyAsync(
                companyId, request.Name, request.FiscalYearId, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BUDGET_DEFINITION_NAME_ALREADY_EXISTS",
                $"A Budget Definition named '{request.Name}' already exists for this Fiscal Year in this Company.");
        }

        var definition = BudgetDefinitionAggregate.Create(
            currentUser.TenantId, companyId, request.Name, request.FiscalYearId, request.Scenario, request.Description, currentUser.UserId);

        budgetDefinitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}
