using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Commands.DeactivateBarcodeTemplate;

public sealed record DeactivateBarcodeTemplateCommand(Guid BarcodeTemplateId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeTemplate";
    public string Action => "Deactivate";
    public string? EntityId => BarcodeTemplateId.ToString();
}

public sealed class DeactivateBarcodeTemplateCommandValidator : AbstractValidator<DeactivateBarcodeTemplateCommand>
{
    public DeactivateBarcodeTemplateCommandValidator() => RuleFor(x => x.BarcodeTemplateId).NotEmpty();
}

public sealed class DeactivateBarcodeTemplateCommandHandler(
    IBarcodeTemplateRepository templateRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<DeactivateBarcodeTemplateCommand>
{
    public async Task Handle(DeactivateBarcodeTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", request.BarcodeTemplateId);

        template.EnsureBelongsToCompany(companyId);
        template.Deactivate(currentUser.UserId);

        templateRepository.Update(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
