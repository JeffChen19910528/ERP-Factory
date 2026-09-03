using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Templates.Dtos;
using ERP.Modules.Barcode.Application.Templates.Mapping;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Barcode.Application.Templates.Queries.GetBarcodeTemplateById;

public sealed record GetBarcodeTemplateByIdQuery(Guid BarcodeTemplateId) : IQuery<BarcodeTemplateDto>;

public sealed class GetBarcodeTemplateByIdQueryHandler(IBarcodeTemplateRepository templateRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBarcodeTemplateByIdQuery, BarcodeTemplateDto>
{
    public async Task<BarcodeTemplateDto> Handle(GetBarcodeTemplateByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var template = await templateRepository.GetByIdAsync(request.BarcodeTemplateId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeTemplate", request.BarcodeTemplateId);

        template.EnsureBelongsToCompany(companyId);

        return template.ToDto();
    }
}
