using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Definitions.Services;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Definitions.Commands.ClearBarcodeDefinitionDefault;

public sealed record ClearBarcodeDefinitionDefaultCommand(Guid BarcodeDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeDefinition";
    public string Action => "ClearDefault";
    public string? EntityId => BarcodeDefinitionId.ToString();
}

public sealed class ClearBarcodeDefinitionDefaultCommandValidator : AbstractValidator<ClearBarcodeDefinitionDefaultCommand>
{
    public ClearBarcodeDefinitionDefaultCommandValidator() => RuleFor(x => x.BarcodeDefinitionId).NotEmpty();
}

public sealed class ClearBarcodeDefinitionDefaultCommandHandler(
    IBarcodeDefinitionRepository definitionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ClearBarcodeDefinitionDefaultCommand>
{
    public async Task Handle(ClearBarcodeDefinitionDefaultCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await definitionRepository.GetByIdAsync(request.BarcodeDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeDefinition", request.BarcodeDefinitionId);

        definition.EnsureBelongsToCompany(companyId);
        definition.ClearDefault(currentUser.UserId);

        definitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
