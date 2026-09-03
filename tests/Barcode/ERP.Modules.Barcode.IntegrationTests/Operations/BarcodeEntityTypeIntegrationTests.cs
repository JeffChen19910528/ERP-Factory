using ERP.Modules.Barcode.Application.Definitions.Commands.CreateBarcodeDefinition;
using ERP.Modules.Barcode.Application.Operations.Queries.GenerateBarcode;
using ERP.Modules.Barcode.Application.Templates.Commands.CreateBarcodeTemplate;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.Modules.Barcode.Infrastructure.Persistence;
using ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using IBarcodeDefinitionRepository = global::ERP.Modules.Barcode.Domain.Definitions.IBarcodeDefinitionRepository;
using IBarcodeTemplateRepository = global::ERP.Modules.Barcode.Domain.Templates.IBarcodeTemplateRepository;

namespace ERP.Modules.Barcode.IntegrationTests.Operations;

/// <summary>
/// Proves the generic EntityType mechanism works for every business entity type this Foundation sprint is
/// scoped to integrate with, before any of those modules are wired to call Barcode - mirrors Attachment
/// Foundation's own "proven against all five entities ... before any of those aggregates exist as real
/// code" precedent exactly (docs/specifications/usecases/core/BarcodeFoundation.md, Acceptance Criteria).
/// No code dependency on any of these modules exists anywhere in Barcode - EntityType is a plain string.
/// </summary>
public class BarcodeEntityTypeIntegrationTests : IDisposable
{
    private readonly BarcodeDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private IBarcodeTemplateRepository TemplateRepo() => new BarcodeTemplateRepository(_dbFactory.Context);

    private IBarcodeDefinitionRepository DefinitionRepo() => new BarcodeDefinitionRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    [Theory]
    [InlineData("MasterData.Product")]
    [InlineData("MasterData.Warehouse")]
    [InlineData("WarehouseManagement.Bin")]
    [InlineData("Inventory.Lot")]
    [InlineData("Inventory.Batch")]
    [InlineData("Inventory.Serial")]
    [InlineData("Sales.ShipmentRequest")]
    [InlineData("Purchase.GoodsReceipt")]
    public async Task Generate_ByEntityType_Should_Succeed_ForEachIntegrationEntityType(string entityType)
    {
        var templateHandler = new CreateBarcodeTemplateCommandHandler(TemplateRepo(), new BarcodeUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());
        var templateId = await templateHandler.Handle(
            new CreateBarcodeTemplateCommand($"{entityType} Label", BarcodeSymbology.Code128, "{Code}", [], null), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var definitionHandler = new CreateBarcodeDefinitionCommandHandler(
            DefinitionRepo(), TemplateRepo(), new BarcodeUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), CurrentUser());
        await definitionHandler.Handle(new CreateBarcodeDefinitionCommand(entityType, templateId, true), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var generateHandler = new GenerateBarcodeQueryHandler(TemplateRepo(), DefinitionRepo(), CurrentUser());
        var result = await generateHandler.Handle(
            new GenerateBarcodeQuery(entityType, null, new Dictionary<string, string> { ["Code"] = "ABC-123" }), CancellationToken.None);

        result.RawValue.Should().Be("ABC-123");
    }

    public void Dispose() => _dbFactory.Dispose();
}
