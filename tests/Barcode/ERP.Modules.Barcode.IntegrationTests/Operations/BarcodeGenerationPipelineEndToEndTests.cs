using ERP.Modules.Barcode.Application.Definitions.Commands.CreateBarcodeDefinition;
using ERP.Modules.Barcode.Application.Operations.Queries.GenerateBarcode;
using ERP.Modules.Barcode.Application.Operations.Queries.ParseBarcode;
using ERP.Modules.Barcode.Application.Operations.Queries.ValidateBarcode;
using ERP.Modules.Barcode.Application.Templates.Commands.CreateBarcodeTemplate;
using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.Modules.Barcode.Infrastructure.Persistence;
using ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBarcodeDefinitionRepository = global::ERP.Modules.Barcode.Domain.Definitions.IBarcodeDefinitionRepository;
using IBarcodeTemplateRepository = global::ERP.Modules.Barcode.Domain.Templates.IBarcodeTemplateRepository;

namespace ERP.Modules.Barcode.IntegrationTests.Operations;

/// <summary>
/// True end-to-end proof of Template+Definition setup through real repositories, then Generate by explicit
/// TemplateId and by EntityType Default lookup, for Ean13/Code128/QrCode/Gs1; Parse/Validate round-trips.
/// </summary>
public class BarcodeGenerationPipelineEndToEndTests : IDisposable
{
    private readonly BarcodeDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private IBarcodeTemplateRepository TemplateRepo() => new BarcodeTemplateRepository(_dbFactory.Context);

    private IBarcodeDefinitionRepository DefinitionRepo() => new BarcodeDefinitionRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    private async Task<Guid> CreateTemplateAsync(CreateBarcodeTemplateCommand command)
    {
        var handler = new CreateBarcodeTemplateCommandHandler(TemplateRepo(), new BarcodeUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());
        var id = await handler.Handle(command, CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    private async Task<Guid> CreateDefinitionAsync(string entityType, Guid templateId, bool isDefault)
    {
        var handler = new CreateBarcodeDefinitionCommandHandler(
            DefinitionRepo(), TemplateRepo(), new BarcodeUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());
        var id = await handler.Handle(new CreateBarcodeDefinitionCommand(entityType, templateId, isDefault), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        return id;
    }

    [Fact]
    public async Task Generate_Ean13_ByExplicitTemplateId_Should_ComputeCheckDigit()
    {
        var templateId = await CreateTemplateAsync(new CreateBarcodeTemplateCommand("Product EAN13", BarcodeSymbology.Ean13, "{Code}", [], null));

        var handler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());
        var result = await handler.Handle(
            new GenerateBarcodeQuery(null, templateId, new Dictionary<string, string> { ["Code"] = "400638133393" }), CancellationToken.None);

        result.RawValue.Should().Be("4006381333931");
        result.Symbology.Should().Be("Ean13");
    }

    [Fact]
    public async Task Generate_ByEntityType_Should_UseDefaultDefinition()
    {
        var templateId = await CreateTemplateAsync(new CreateBarcodeTemplateCommand("Product Code128", BarcodeSymbology.Code128, "{Sku}", [], null));
        await CreateDefinitionAsync("MasterData.Product", templateId, true);

        var handler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());
        var result = await handler.Handle(
            new GenerateBarcodeQuery("MasterData.Product", null, new Dictionary<string, string> { ["Sku"] = "SKU-001" }), CancellationToken.None);

        result.RawValue.Should().Be("SKU-001");
        result.Symbology.Should().Be("Code128");
    }

    [Fact]
    public async Task Generate_QrCode_Should_PassThroughComposedValue()
    {
        var templateId = await CreateTemplateAsync(new CreateBarcodeTemplateCommand("Product QR", BarcodeSymbology.QrCode, "https://example.test/p/{Id}", [], null));

        var handler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());
        var result = await handler.Handle(
            new GenerateBarcodeQuery(null, templateId, new Dictionary<string, string> { ["Id"] = "123" }), CancellationToken.None);

        result.RawValue.Should().Be("https://example.test/p/123");
    }

    [Fact]
    public async Task Generate_Gs1_Should_ComposeElementString()
    {
        var templateId = await CreateTemplateAsync(new CreateBarcodeTemplateCommand(
            "Lot GS1", BarcodeSymbology.Gs1, null,
            [new CreateBarcodeTemplateGs1ElementInput("01", "GTIN", 0), new CreateBarcodeTemplateGs1ElementInput("10", "BatchOrLot", 1)], null));

        var handler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());
        var result = await handler.Handle(
            new GenerateBarcodeQuery(
                null, templateId, new Dictionary<string, string> { ["GTIN"] = "00012345678905", ["BatchOrLot"] = "B100" }),
            CancellationToken.None);

        result.RawValue.Should().Be("0100012345678905" + "10B100");
        result.Symbology.Should().Be("Gs1");
    }

    [Fact]
    public async Task Generate_Should_Throw_When_NoDefaultDefinitionExists()
    {
        var handler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());

        var act = () => handler.Handle(new GenerateBarcodeQuery("Unknown.EntityType", null, new Dictionary<string, string>()), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().Where(e => e.ErrorCode == "BARCODE_DEFINITION_NOT_FOUND");
    }

    [Fact]
    public async Task ParseAndValidate_Ean13_Should_RoundTrip()
    {
        var parseHandler = new ParseBarcodeQueryHandler();
        var validateHandler = new ValidateBarcodeQueryHandler();

        var parsed = await parseHandler.Handle(new ParseBarcodeQuery("4006381333931", BarcodeSymbology.Ean13), CancellationToken.None);
        var validated = await validateHandler.Handle(new ValidateBarcodeQuery("4006381333931", BarcodeSymbology.Ean13), CancellationToken.None);

        parsed.IsValid.Should().BeTrue();
        parsed.Fields["Value"].Should().Be("4006381333931");
        validated.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task ParseAndValidate_Gs1_Should_RoundTrip()
    {
        var raw = "0100012345678905" + "10B100" + Domain.Symbologies.Gs1Codec.GroupSeparator + "21SN1";
        var parseHandler = new ParseBarcodeQueryHandler();
        var validateHandler = new ValidateBarcodeQueryHandler();

        var parsed = await parseHandler.Handle(new ParseBarcodeQuery(raw, BarcodeSymbology.Gs1), CancellationToken.None);
        var validated = await validateHandler.Handle(new ValidateBarcodeQuery(raw, BarcodeSymbology.Gs1), CancellationToken.None);

        parsed.IsValid.Should().BeTrue();
        parsed.Fields["GTIN"].Should().Be("00012345678905");
        parsed.Fields["SerialNumber"].Should().Be("SN1");
        validated.IsValid.Should().BeTrue();
    }

    public void Dispose() => _dbFactory.Dispose();
}
