using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Commands.CloseBatch;

public sealed record CloseBatchCommand(Guid BatchId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Batch";
    public string Action => "Close";
    public string? EntityId => BatchId.ToString();
}

public sealed class CloseBatchCommandValidator : AbstractValidator<CloseBatchCommand>
{
    public CloseBatchCommandValidator() => RuleFor(x => x.BatchId).NotEmpty();
}

public sealed class CloseBatchCommandHandler(
    IBatchRepository batchRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CloseBatchCommand>
{
    public async Task Handle(CloseBatchCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);
        batch.Close(currentUser.UserId);

        batchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
