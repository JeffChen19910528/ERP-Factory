using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Commands.DeleteBarcodeTemplate;

public sealed record DeleteBarcodeTemplateCommand(Guid BarcodeTemplateId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeTemplate";
    public string Action => "Delete";
    public string? EntityId => BarcodeTemplateId.ToString();
}

public sealed class DeleteBarcodeTemplateCommandValidator : AbstractValidator<DeleteBarcodeTemplateCommand>
{
    public DeleteBarcodeTemplateCommandValidator() => RuleFor(x => x.BarcodeTemplateId).NotEmpty();
}

public sealed class DeleteBarcodeTemplateCommandHandler(
    IBarcodeTemplateRepository templateRepository, IBarcodeDefinitionRepository definitionRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeleteBarcodeTemplateCommand>
{
    public async Task Handle(DeleteBarcodeTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", request.BarcodeTemplateId);

        template.EnsureBelongsToCompany(companyId);

        if (await definitionRepository.AnyReferencingTemplateAsync(request.BarcodeTemplateId, cancellationToken))
        {
            throw new BusinessRuleViolationException("BARCODE_TEMPLATE_IN_USE", "This Barcode Template is still referenced by a Barcode Definition.");
        }

        template.Delete(currentUser.UserId);

        templateRepository.Update(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
