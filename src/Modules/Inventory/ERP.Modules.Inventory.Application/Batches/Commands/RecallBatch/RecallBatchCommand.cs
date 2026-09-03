using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Commands.RecallBatch;

public sealed record RecallBatchCommand(Guid BatchId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Batch";
    public string Action => "Recall";
    public string? EntityId => BatchId.ToString();
}

public sealed class RecallBatchCommandValidator : AbstractValidator<RecallBatchCommand>
{
    public RecallBatchCommandValidator() => RuleFor(x => x.BatchId).NotEmpty();
}

public sealed class RecallBatchCommandHandler(
    IBatchRepository batchRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<RecallBatchCommand>
{
    public async Task Handle(RecallBatchCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);
        batch.Recall(currentUser.UserId);

        batchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
