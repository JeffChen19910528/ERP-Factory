using ERP.Modules.Barcode.Application.Definitions.Services;
using ERP.Modules.Barcode.Application.Templates.Services;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Barcode.IntegrationTests;

public class BarcodeCompanyGuardTests
{
    [Fact]
    public void BarcodeTemplate_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var template = BarcodeTemplate.Create(Guid.NewGuid(), Guid.NewGuid(), "Name", BarcodeSymbology.Ean13, "{Code}", [], null, Guid.NewGuid());

        var act = () => template.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void BarcodeDefinition_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var definition = BarcodeDefinition.Create(Guid.NewGuid(), Guid.NewGuid(), "MasterData.Product", Guid.NewGuid(), false, Guid.NewGuid());

        var act = () => definition.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }
}
