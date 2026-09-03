using ERP.Modules.Reporting.Application.ReportDefinitions.Dtos;
using ERP.Modules.Reporting.Domain.ReportDefinitions;

namespace ERP.Modules.Reporting.Application.ReportDefinitions.Mapping;

public static class ReportDefinitionMapping
{
    public static ReportDefinitionDto ToDto(this ReportDefinition definition) => new(
        definition.Id,
        definition.Code,
        definition.Name,
        definition.Description,
        definition.ProviderKey,
        definition.Template.ToDto(),
        definition.Status.ToString(),
        definition.Parameters
            .Select(p => new ReportParameterDto(p.Id, p.Name, p.DataType.ToString(), p.Required, p.DefaultValue))
            .ToList());

    public static ReportTemplateDto ToDto(this ReportTemplate template) => new(
        template.Columns.Select(c => new ReportTemplateColumnDto(c.FieldName, c.DisplayLabel, c.Order, c.Format)).ToList(),
        template.GroupByFields.ToList(),
        template.SortByField,
        template.SortDescending);

    public static ReportTemplate ToDomain(this ReportTemplateDto dto) => new(
        dto.Columns.Select(c => new ReportTemplateColumn(c.FieldName, c.DisplayLabel, c.Order, c.Format)).ToList(),
        dto.GroupByFields.ToList(),
        dto.SortByField,
        dto.SortDescending);
}
