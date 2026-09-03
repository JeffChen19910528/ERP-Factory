using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Commands.CreateBarcodeTemplate;

public sealed record CreateBarcodeTemplateGs1ElementInput(string ApplicationIdentifier, string FieldName, int Order);

public sealed record CreateBarcodeTemplateCommand(
    string Name, BarcodeSymbology Symbology, string? FormatPattern, IReadOnlyCollection<CreateBarcodeTemplateGs1ElementInput> Gs1Elements,
    string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Barcode";
    public string EntityName => "BarcodeTemplate";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBarcodeTemplateCommandValidator : AbstractValidator<CreateBarcodeTemplateCommand>
{
    public CreateBarcodeTemplateCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
    }
}

public sealed class CreateBarcodeTemplateCommandHandler(
    IBarcodeTemplateRepository templateRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateBarcodeTemplateCommand, Guid>
{
    public async Task<Guid> Handle(CreateBarcodeTemplateCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Barcode Template.");

        var template = BarcodeTemplate.Create(
            currentUser.TenantId, companyId, request.Name, request.Symbology, request.FormatPattern,
            request.Gs1Elements.Select(e => new Gs1ElementInput(e.ApplicationIdentifier, e.FieldName, e.Order)).ToArray(),
            request.Remark, currentUser.UserId);

        templateRepository.Add(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return template.Id;
    }
}
