using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Commands.UpdateBarcodeTemplate;

public sealed record UpdateBarcodeTemplateGs1ElementInput(string ApplicationIdentifier, string FieldName, int Order);

public sealed record UpdateBarcodeTemplateCommand(
    Guid BarcodeTemplateId, string? FormatPattern, IReadOnlyCollection<UpdateBarcodeTemplateGs1ElementInput> Gs1Elements, string? Remark)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeTemplate";
    public string Action => "Update";
    public string? EntityId => BarcodeTemplateId.ToString();
}

public sealed class UpdateBarcodeTemplateCommandValidator : AbstractValidator<UpdateBarcodeTemplateCommand>
{
    public UpdateBarcodeTemplateCommandValidator() => RuleFor(x => x.BarcodeTemplateId).NotEmpty();
}

public sealed class UpdateBarcodeTemplateCommandHandler(
    IBarcodeTemplateRepository templateRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<UpdateBarcodeTemplateCommand>
{
    public async Task Handle(UpdateBarcodeTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", request.BarcodeTemplateId);

        template.EnsureBelongsToCompany(companyId);

        template.Update(
            request.FormatPattern,
            request.Gs1Elements.Select(e => new Gs1ElementInput(e.ApplicationIdentifier, e.FieldName, e.Order)).ToArray(),
            request.Remark, currentUser.UserId);

        templateRepository.Update(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
