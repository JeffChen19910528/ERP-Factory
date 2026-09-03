using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Barcode.Application.Definitions.Dtos;
using ERP.Modules.Barcode.Application.Definitions.Mapping;
using ERP.Modules.Barcode.Application.Definitions.Services;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Barcode.Application.Definitions.Queries.GetBarcodeDefinitionById;

public sealed record GetBarcodeDefinitionByIdQuery(Guid BarcodeDefinitionId) : IQuery<BarcodeDefinitionDto>;

public sealed class GetBarcodeDefinitionByIdQueryHandler(IBarcodeDefinitionRepository definitionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBarcodeDefinitionByIdQuery, BarcodeDefinitionDto>
{
    public async Task<BarcodeDefinitionDto> Handle(GetBarcodeDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var definition = await definitionRepository.GetByIdAsync(request.BarcodeDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BarcodeDefinition", request.BarcodeDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        return definition.ToDto();
    }
}
