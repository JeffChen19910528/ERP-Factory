using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Definitions.Commands.CreateBarcodeDefinition;

public sealed record CreateBarcodeDefinitionCommand(string EntityType, Guid BarcodeTemplateId, bool IsDefault) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeDefinition";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBarcodeDefinitionCommandValidator : AbstractValidator<CreateBarcodeDefinitionCommand>
{
    public CreateBarcodeDefinitionCommandValidator()
    {
        RuleFor(x => x.EntityType).NotEmpty();
        RuleFor(x => x.BarcodeTemplateId).NotEmpty();
    }
}

public sealed class CreateBarcodeDefinitionCommandHandler(
    IBarcodeDefinitionRepository definitionRepository, IBarcodeTemplateRepository templateRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBarcodeDefinitionCommand, Guid>
{
    public async Task<Guid> Handle(CreateBarcodeDefinitionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Barcode Definition.");

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new DomainException("BARCODE_TEMPLATE_NOT_FOUND", "The referenced Barcode Template does not exist.");

        if (template.CompanyId != companyId)
        {
            throw new DomainException("BARCODE_TEMPLATE_NOT_FOUND", "The referenced Barcode Template does not exist.");
        }

        if (request.IsDefault && await definitionRepository.ExistsDefaultForEntityTypeAsync(companyId, request.EntityType, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "BARCODE_DEFINITION_DEFAULT_ALREADY_EXISTS", $"A Default Barcode Definition already exists for EntityType '{request.EntityType}'.");
        }

        var definition = BarcodeDefinition.Create(currentUser.TenantId, companyId, request.EntityType, request.BarcodeTemplateId, request.IsDefault, currentUser.UserId);

        definitionRepository.Add(definition);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return definition.Id;
    }
}
