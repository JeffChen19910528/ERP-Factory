using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.Application.Budget.Commands.SubmitBudgetDefinition;

public sealed record SubmitBudgetDefinitionCommand(Guid BudgetDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BudgetDefinition";
    public string Action => "Submit";
    public string? EntityId => BudgetDefinitionId.ToString();
}

public sealed class SubmitBudgetDefinitionCommandValidator : AbstractValidator<SubmitBudgetDefinitionCommand>
{
    public SubmitBudgetDefinitionCommandValidator() => RuleFor(x => x.BudgetDefinitionId).NotEmpty();
}

/// <summary>Submitting a Budget Definition starts a real approval instance in the Workflow module - this
/// handler never decides Approve/Reject itself, mirroring SubmitVoucherCommandHandler exactly
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 6). A current Version with zero
/// Lines is refused with BUDGET_VERSION_HAS_NO_LINES before any Workflow instance is started.</summary>
public sealed class SubmitBudgetDefinitionCommandHandler(
    IBudgetDefinitionRepository budgetDefinitionRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitBudgetDefinitionCommand>
{
    private const string DocumentType = "BudgetApproval";
    private const string TargetModule = "Finance.Budget";

    public async Task Handle(SubmitBudgetDefinitionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await budgetDefinitionRepository.GetByIdAsync(request.BudgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", request.BudgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);
        definition.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(
            DocumentType, TargetModule, definition.Id.ToString(), cancellationToken);
        definition.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        budgetDefinitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
