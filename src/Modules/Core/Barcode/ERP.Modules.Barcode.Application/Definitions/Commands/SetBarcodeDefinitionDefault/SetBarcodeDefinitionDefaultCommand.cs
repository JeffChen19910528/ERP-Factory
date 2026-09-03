using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Definitions.Services;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Definitions.Commands.SetBarcodeDefinitionDefault;

/// <summary>Setting a new Default never implicitly clears another Definition's own Default flag - the
/// caller must explicitly ClearDefault the old one first (Business Rule 3,
/// docs/specifications/usecases/core/BarcodeFoundation.md), so this throws rather than silently swapping.</summary>
public sealed record SetBarcodeDefinitionDefaultCommand(Guid BarcodeDefinitionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeDefinition";
    public string Action => "SetDefault";
    public string? EntityId => BarcodeDefinitionId.ToString();
}

public sealed class SetBarcodeDefinitionDefaultCommandValidator : AbstractValidator<SetBarcodeDefinitionDefaultCommand>
{
    public SetBarcodeDefinitionDefaultCommandValidator() => RuleFor(x => x.BarcodeDefinitionId).NotEmpty();
}

public sealed class SetBarcodeDefinitionDefaultCommandHandler(
    IBarcodeDefinitionRepository definitionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SetBarcodeDefinitionDefaultCommand>
{
    public async Task Handle(SetBarcodeDefinitionDefaultCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await definitionRepository.GetByIdAsync(request.BarcodeDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeDefinition", request.BarcodeDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        if (await definitionRepository.ExistsDefaultForEntityTypeAsync(companyId, definition.EntityType, definition.Id, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BARCODE_DEFINITION_DEFAULT_ALREADY_EXISTS", $"A Default Barcode Definition already exists for EntityType '{definition.EntityType}'.");
        }

        definition.SetDefault(currentUser.UserId);

        definitionRepository.Update(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
