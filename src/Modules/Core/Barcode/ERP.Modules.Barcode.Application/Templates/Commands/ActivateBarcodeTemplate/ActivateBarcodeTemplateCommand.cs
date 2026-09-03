using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Commands.ActivateBarcodeTemplate;

public sealed record ActivateBarcodeTemplateCommand(Guid BarcodeTemplateId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeTemplate";
    public string Action => "Activate";
    public string? EntityId => BarcodeTemplateId.ToString();
}

public sealed class ActivateBarcodeTemplateCommandValidator : AbstractValidator<ActivateBarcodeTemplateCommand>
{
    public ActivateBarcodeTemplateCommandValidator() => RuleFor(x => x.BarcodeTemplateId).NotEmpty();
}

public sealed class ActivateBarcodeTemplateCommandHandler(
    IBarcodeTemplateRepository templateRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ActivateBarcodeTemplateCommand>
{
    public async Task Handle(ActivateBarcodeTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", request.BarcodeTemplateId);

        template.EnsureBelongsToCompany(companyId);
        template.Activate(currentUser.UserId);

        templateRepository.Update(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
