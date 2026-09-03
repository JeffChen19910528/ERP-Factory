using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.Commands.SubmitYearEndClosing;

/// <summary>Draft -> PendingApproval, starts a Workflow approval instance. Re-validates
/// YEAR_END_CLOSING_ALREADY_PENDING (Business Rule 2/9) immediately before the Domain Submit call.
///
/// <paramref name="ExpectedClosingType"/> (security review fix, 2026-08-28): mirrors
/// SubmitPeriodClosingCommand's own identical fix - Reopen is the more sensitive action and is gated by a
/// distinct permission/endpoint; this field lets the Handler assert the loaded row's own ClosingType matches
/// the endpoint used (CLOSING_TYPE_ENDPOINT_MISMATCH).</summary>
public sealed record SubmitYearEndClosingCommand(Guid YearEndClosingId, ClosingType ExpectedClosingType) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "YearEndClosing";
    public string Action => "Submit";
    public string? EntityId => YearEndClosingId.ToString();
}

public sealed class SubmitYearEndClosingCommandValidator : AbstractValidator<SubmitYearEndClosingCommand>
{
    public SubmitYearEndClosingCommandValidator() => RuleFor(x => x.YearEndClosingId).NotEmpty();
}

public sealed class SubmitYearEndClosingCommandHandler(
    IYearEndClosingRepository yearEndClosingRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitYearEndClosingCommand>
{
    private const string TargetModule = "Finance.YearEndClosing";

    public async Task Handle(SubmitYearEndClosingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var yearEndClosing = await yearEndClosingRepository.GetByIdAsync(request.YearEndClosingId, cancellationToken)
            ?? throw new EntityNotFoundException("YearEndClosing", request.YearEndClosingId);

        yearEndClosing.EnsureBelongsToCompany(companyId);

        if (yearEndClosing.ClosingType != request.ExpectedClosingType)
        {
            throw new BusinessRuleViolationException(
                "CLOSING_TYPE_ENDPOINT_MISMATCH",
                $"This Year-End Closing is a {yearEndClosing.ClosingType} attempt and cannot be Submitted through the {request.ExpectedClosingType} endpoint.");
        }

        if (await yearEndClosingRepository.HasPendingAttemptAsync(companyId, yearEndClosing.FiscalYearId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "YEAR_END_CLOSING_ALREADY_PENDING", "Another PendingApproval Closing/Reopen attempt already exists for this Fiscal Year.");
        }

        yearEndClosing.Submit(currentUser.UserId);

        var documentType = yearEndClosing.ClosingType == ClosingType.YearReopen ? "Finance.YearEndClosing.Reopen" : "Finance.YearEndClosing.Close";
        var workflowInstanceId = await workflowService.StartApprovalAsync(
            documentType, TargetModule, yearEndClosing.Id.ToString(), cancellationToken);
        yearEndClosing.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        yearEndClosingRepository.Update(yearEndClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
