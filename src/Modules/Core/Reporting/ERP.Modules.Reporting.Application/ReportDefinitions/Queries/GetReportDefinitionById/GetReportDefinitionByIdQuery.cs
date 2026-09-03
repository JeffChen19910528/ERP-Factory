using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Application.ReportDefinitions.Mapping;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Queries.GetReportDefinitionById;

public sealed record GetReportDefinitionByIdQuery(Guid ReportDefinitionId) : IQuery<ReportDefinitionDto>;

public sealed class GetReportDefinitionByIdQueryHandler(IReportDefinitionRepository reportDefinitionRepository)
    : IRequestHandler<GetReportDefinitionByIdQuery, ReportDefinitionDto>
{
    public async Task<ReportDefinitionDto> Handle(GetReportDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var definition = await reportDefinitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        return definition.ToDto();
    }
}
