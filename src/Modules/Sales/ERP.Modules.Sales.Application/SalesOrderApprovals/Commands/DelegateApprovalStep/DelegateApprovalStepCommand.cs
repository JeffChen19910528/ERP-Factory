using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.SalesOrderApprovals.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderApprovalRepository = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.ISalesOrderApprovalRepository;

namespace ERP.Modules.Sales.Application.SalesOrderApprovals.Commands.DelegateApprovalStep;

public sealed record DelegateApprovalStepCommand(Guid SalesOrderId, int? StepNumber, Guid ToApproverId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "DelegateApproval";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class DelegateApprovalStepCommandValidator : AbstractValidator<DelegateApprovalStepCommand>
{
    public DelegateApprovalStepCommandValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.ToApproverId).NotEmpty();
    }
}

public sealed class DelegateApprovalStepCommandHandler(
    SalesOrderApprovalRepository salesOrderApprovalRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DelegateApprovalStepCommand>
{
    public async Task Handle(DelegateApprovalStepCommand request, CancellationToken cancellationToken)
    {
        var approval = await salesOrderApprovalRepository.GetBySalesOrderIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrderApproval", request.SalesOrderId);

        var stepNumber = request.StepNumber ?? ActionableStepResolver.ResolveSingleActionableStep(approval);

        approval.Delegate(stepNumber, currentUser.UserId, request.ToApproverId, currentUser.UserId);
        salesOrderApprovalRepository.Update(approval);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
