using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Commands.CancelWave;

/// <summary>
/// Available from Draft or Released - any non-terminal Status (Business Rule 8, docs/specifications/
/// usecases/warehouse/WavePicking.md). Never cascades to member Pick Lists - this handler never calls
/// CancelPickListCommand or touches any PickList/WarehouseTask state; Picking remains independently
/// responsible for its own Cancel action.
/// </summary>
public sealed record CancelWaveCommand(Guid WaveId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Wave";
    public string Action => "Cancel";
    public string? EntityId => WaveId.ToString();
}

public sealed class CancelWaveCommandValidator : AbstractValidator<CancelWaveCommand>
{
    public CancelWaveCommandValidator() => RuleFor(x => x.WaveId).NotEmpty();
}

public sealed class CancelWaveCommandHandler(IWaveRepository waveRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelWaveCommand>
{
    public async Task Handle(CancelWaveCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);
        wave.Cancel(currentUser.UserId);

        waveRepository.Update(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
