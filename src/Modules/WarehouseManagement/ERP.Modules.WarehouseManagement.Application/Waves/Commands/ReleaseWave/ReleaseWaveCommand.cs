using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Commands.ReleaseWave;

/// <summary>
/// Requires Status == Draft, transitions to Released (Business Rule 6, docs/specifications/usecases/
/// warehouse/WavePicking.md). Zero side effect on any member PickList/WarehouseTask - no Picking command is
/// called, no IPickListRepository write happens. Invoked either by a manual UI action or, identically, by
/// WaveRfScanConfirmationHandler re-dispatching a Wave label RF scan - a Wave label scan and a manual Release
/// button press are structurally the same action (Business Rule 10).
/// </summary>
public sealed record ReleaseWaveCommand(Guid WaveId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Wave";
    public string Action => "Release";
    public string? EntityId => WaveId.ToString();
}

public sealed class ReleaseWaveCommandValidator : AbstractValidator<ReleaseWaveCommand>
{
    public ReleaseWaveCommandValidator() => RuleFor(x => x.WaveId).NotEmpty();
}

public sealed class ReleaseWaveCommandHandler(IWaveRepository waveRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReleaseWaveCommand>
{
    public async Task Handle(ReleaseWaveCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);
        wave.Release(currentUser.UserId);

        waveRepository.Update(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
