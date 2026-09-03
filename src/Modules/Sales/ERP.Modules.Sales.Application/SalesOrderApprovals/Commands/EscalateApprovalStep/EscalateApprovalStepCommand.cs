using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.EscalateApprovalStep;

/// <summary>Manually-triggered (see SalesOrderApproval.Escalate's doc comment - no scheduler or
/// org-hierarchy service exists to automate this).</summary>
public sealed record EscalateApprovalStepCommand(Guid SalesOrderId, int? StepNumber, string? Reason) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "EscalateApproval";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class EscalateApprovalStepCommandValidator : AbstractValidator<EscalateApprovalStepCommand>
{
    public EscalateApprovalStepCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class EscalateApprovalStepCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<EscalateApprovalStepCommand>
{
    public async Task Handle(EscalateApprovalStepCommand request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        var stepNumber = request.StepNumber ?? ActionableStepResolver.ResolveSingleActionableStep(approval);

        approval.Escalate(stepNumber, request.Reason, currentUser.UserId);
        salesOrderApprovalRepository.Update(approval);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
