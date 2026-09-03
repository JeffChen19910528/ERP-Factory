using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.AddBudgetLine;

public sealed record AddBudgetLineCommand(Guid BudgetDefinitionId, BudgetLineRequest Line) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "AddLine";
    public string? EntityId => BudgetDefinitionId.ToString();
}

public sealed class AddBudgetLineCommandValidator : AbstractValidator<AddBudgetLineCommand>
{
    public AddBudgetLineCommandValidator()
    {
        RuleFor(x => x.BudgetDefinitionId).NotEmpty();
        RuleFor(x => x.Line).NotNull().SetValidator(new BudgetLineRequestValidator());
    }
}

public sealed class BudgetLineRequestValidator : AbstractValidator<BudgetLineRequest>
{
    private const int CostCenterMaxLength = 100;
    private const int ProjectMaxLength = 100;

    public BudgetLineRequestValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0).WithMessage("A Budget Line Amount must be greater than zero.");
        RuleFor(x => x.CostCenter).MaximumLength(CostCenterMaxLength);
        RuleFor(x => x.Project).MaximumLength(ProjectMaxLength);
        RuleFor(x => x.Category).IsInEnum();
    }
}

/// <summary>Adds one allocation cell to the Definition's current Draft Version. A Frozen Version rejects this
/// with BUDGET_VERSION_IS_FROZEN (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule
/// 3/7).</summary>
public sealed class AddBudgetLineCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IFiscalYearRepository fiscalYearRepository, BudgetLineValidation lineValidation,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<AddBudgetLineCommand>
{
    public async Task Handle(AddBudgetLineCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.BudgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.BudgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        var fiscalYear = await BudgetFiscalYearResolution.RequireInCompanyAsync(
            fiscalYearRepository, companyId, definition.FiscalYearId, cancellationToken);

        var inputs = await lineValidation.ValidateAndBuildAsync(companyId, fiscalYear, [request.Line], cancellationToken);

        definition.AddLine(inputs[0], currentUser.UserId);

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
