using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;

namespace ERP.Modules.Inventory.Application.Batches.Commands.ReleaseBatch;

public sealed record ReleaseBatchCommand(Guid BatchId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Batch";
    public string Action => "Release";
    public string? EntityId => BatchId.ToString();
}

public sealed class ReleaseBatchCommandValidator : AbstractValidator<ReleaseBatchCommand>
{
    public ReleaseBatchCommandValidator() => RuleFor(x => x.BatchId).NotEmpty();
}

public sealed class ReleaseBatchCommandHandler(
    IBatchRepository batchRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReleaseBatchCommand>
{
    public async Task Handle(ReleaseBatchCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);
        batch.Release(currentUser.UserId);

        batchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
