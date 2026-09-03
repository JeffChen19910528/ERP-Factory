using System.Text;
using ERP.Modules.ImportExport.Application.Parsing;
using ERP.Modules.ImportExport.Infrastructure.Parsing;
using FluentAssertions;

namespace ERP.Modules.ImportExport.UnitTests.Application;

public class CsvFileParserTests
{
    private readonly CsvFileParser _parser = new();

    private static Stream ToStream(string content) => new MemoryStream(Encoding.UTF8.GetBytes(content));

    [Fact]
    public async Task ParseAsync_Should_ReturnHeadersAndRows()
    {
        var content = "RoleCode,PermissionCode\r\nADMIN,Sales.Order.Read\r\nSALES,Sales.Order.Create\r\n";

        var result = await _parser.ParseAsync(ToStream(content));

        result.Headers.Should().Equal("RoleCode", "PermissionCode");
        result.Rows.Should().HaveCount(2);
        result.Rows[0].RowNumber.Should().Be(1);
        result.Rows[0].Get("RoleCode").Should().Be("ADMIN");
        result.Rows[1].Get("PermissionCode").Should().Be("Sales.Order.Create");
    }

    [Fact]
    public async Task ParseAsync_Should_HandleQuotedFieldsWithEmbeddedCommasAndQuotes()
    {
        var content = "RoleCode,Description\r\nADMIN,\"Full access, includes \"\"everything\"\"\"\r\n";

        var result = await _parser.ParseAsync(ToStream(content));

        result.Rows.Should().HaveCount(1);
        result.Rows[0].Get("Description").Should().Be("Full access, includes \"everything\"");
    }

    [Fact]
    public async Task ParseAsync_Should_Throw_When_FileIsEmpty()
    {
        var act = () => _parser.ParseAsync(ToStream(""));

        await act.Should().ThrowAsync<FileParseException>();
    }

    [Fact]
    public async Task ParseAsync_Should_TreatMissingTrailingFields_AsNull()
    {
        var content = "RoleCode,PermissionCode,Notes\r\nADMIN,Sales.Order.Read\r\n";

        var result = await _parser.ParseAsync(ToStream(content));

        result.Rows[0].Get("Notes").Should().BeNull();
    }

    [Fact]
    public async Task ParseAsync_Should_SkipTrailingBlankLine()
    {
        var content = "RoleCode,PermissionCode\r\nADMIN,Sales.Order.Read\r\n\r\n";

        var result = await _parser.ParseAsync(ToStream(content));

        result.Rows.Should().HaveCount(1);
    }
}
