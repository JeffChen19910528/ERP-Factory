using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Commands.QuarantineSerial;

public sealed record QuarantineSerialCommand(Guid SerialId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Serial";
    public string Action => "Quarantine";
    public string? EntityId => SerialId.ToString();
}

public sealed class QuarantineSerialCommandValidator : AbstractValidator<QuarantineSerialCommand>
{
    public QuarantineSerialCommandValidator() => RuleFor(x => x.SerialId).NotEmpty();
}

public sealed class QuarantineSerialCommandHandler(
    ISerialRepository serialRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<QuarantineSerialCommand>
{
    public async Task Handle(QuarantineSerialCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);
        serial.Quarantine(currentUser.UserId);

        serialRepository.Update(serial);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
