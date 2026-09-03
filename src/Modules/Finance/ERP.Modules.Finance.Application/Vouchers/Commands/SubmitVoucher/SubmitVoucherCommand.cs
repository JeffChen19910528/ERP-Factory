using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.Application.Vouchers.Commands.SubmitVoucher;

public sealed record SubmitVoucherCommand(Guid VoucherId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Voucher";
    public string Action => "Submit";
    public string? EntityId => VoucherId.ToString();
}

public sealed class SubmitVoucherCommandValidator : AbstractValidator<SubmitVoucherCommand>
{
    public SubmitVoucherCommandValidator() => RuleFor(x => x.VoucherId).NotEmpty();
}

/// <summary>Submitting a Voucher starts an approval instance in the Workflow module - this handler never
/// decides Approve/Reject itself, mirroring SubmitPurchaseOrderCommandHandler exactly
/// (docs/specifications/usecases/finance/Voucher.md, Business Rule 4).</summary>
public sealed class SubmitVoucherCommandHandler(
    IVoucherRepository voucherRepository, IWorkflowService workflowService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SubmitVoucherCommand>
{
    private const string DocumentType = "VoucherApproval";
    private const string TargetModule = "Finance.Voucher";

    public async Task Handle(SubmitVoucherCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var voucher = await voucherRepository.GetByIdAsync(request.VoucherId, cancellationToken)
            ?? throw new EntityNotFoundException("Voucher", request.VoucherId);

        voucher.EnsureBelongsToCompany(companyId);
        voucher.Submit(currentUser.UserId);

        var workflowInstanceId = await workflowService.StartApprovalAsync(DocumentType, TargetModule, voucher.Id.ToString(), cancellationToken);
        voucher.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        voucherRepository.Update(voucher);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
