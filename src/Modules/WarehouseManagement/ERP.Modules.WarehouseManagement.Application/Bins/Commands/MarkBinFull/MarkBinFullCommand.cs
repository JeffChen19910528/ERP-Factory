using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.MarkBinFull;

public sealed record MarkBinFullCommand(Guid BinId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "MarkFull";
    public string? EntityId => BinId.ToString();
}

public sealed class MarkBinFullCommandValidator : AbstractValidator<MarkBinFullCommand>
{
    public MarkBinFullCommandValidator() => RuleFor(x => x.BinId).NotEmpty();
}

public sealed class MarkBinFullCommandHandler(
    IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<MarkBinFullCommand>
{
    public async Task Handle(MarkBinFullCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);
        bin.MarkFull(currentUser.UserId);

        binRepository.Update(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
