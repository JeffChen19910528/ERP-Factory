using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerNote;

public sealed record SubmitCustomerNoteCommand(Guid CustomerNoteId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CustomerNote";
    public string Action => "Submit";
    public string? EntityId => CustomerNoteId.ToString();
}

public sealed class SubmitCustomerNoteCommandValidator : AbstractValidator<SubmitCustomerNoteCommand>
{
    public SubmitCustomerNoteCommandValidator() => RuleFor(x => x.CustomerNoteId).NotEmpty();
}

public sealed class SubmitCustomerNoteCommandHandler(
    ICustomerNoteRepository noteRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitCustomerNoteCommand>
{
    private const string DocumentType = "CustomerNoteApproval";
    private const string TargetModule = "Finance.CustomerNote";

    public async Task Handle(SubmitCustomerNoteCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var note = await noteRepository.GetByIdAsync(request.CustomerNoteId, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerNote", request.CustomerNoteId);

        note.EnsureBelongsToCompany(companyId);
        note.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, note.Id.ToString(), cancellationToken);
        note.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        noteRepository.Update(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
