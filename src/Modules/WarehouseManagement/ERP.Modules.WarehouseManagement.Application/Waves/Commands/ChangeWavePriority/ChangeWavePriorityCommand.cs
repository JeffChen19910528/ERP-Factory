using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;
using WavePriority = global::ERP.Modules.WarehouseManagement.Domain.Waves.WavePriority;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Commands.ChangeWavePriority;

/// <summary>Changeable any time before a terminal Wave Status (Business Rule 4, docs/specifications/
/// usecases/warehouse/WavePicking.md) - descriptive/informational only, never written back to any member
/// PickList's or WarehouseTask's own independent Priority field.</summary>
public sealed record ChangeWavePriorityCommand(Guid WaveId, WavePriority Priority) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Wave";
    public string Action => "ChangePriority";
    public string? EntityId => WaveId.ToString();
}

public sealed class ChangeWavePriorityCommandValidator : AbstractValidator<ChangeWavePriorityCommand>
{
    public ChangeWavePriorityCommandValidator() => RuleFor(x => x.WaveId).NotEmpty();
}

public sealed class ChangeWavePriorityCommandHandler(IWaveRepository waveRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ChangeWavePriorityCommand>
{
    public async Task Handle(ChangeWavePriorityCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);
        wave.ChangePriority(request.Priority, currentUser.UserId);

        waveRepository.Update(wave);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
