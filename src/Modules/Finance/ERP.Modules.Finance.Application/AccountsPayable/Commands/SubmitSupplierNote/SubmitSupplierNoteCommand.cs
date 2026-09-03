using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierNote;

public sealed record SubmitSupplierNoteCommand(Guid SupplierNoteId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "SupplierNote";
    public string Action => "Submit";
    public string? EntityId => SupplierNoteId.ToString();
}

public sealed class SubmitSupplierNoteCommandValidator : AbstractValidator<SubmitSupplierNoteCommand>
{
    public SubmitSupplierNoteCommandValidator() => RuleFor(x => x.SupplierNoteId).NotEmpty();
}

public sealed class SubmitSupplierNoteCommandHandler(
    ISupplierNoteRepository noteRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitSupplierNoteCommand>
{
    private const string DocumentType = "SupplierNoteApproval";
    private const string TargetModule = "Finance.SupplierNote";

    public async Task Handle(SubmitSupplierNoteCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var note = await noteRepository.GetByIdAsync(request.SupplierNoteId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierNote", request.SupplierNoteId);

        note.EnsureBelongsToCompany(companyId);
        note.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, note.Id.ToString(), cancellationToken);
        note.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        noteRepository.Update(note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
