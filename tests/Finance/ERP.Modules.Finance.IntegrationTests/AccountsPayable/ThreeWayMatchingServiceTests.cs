using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Domain.AccountsPayable;
using FluentAssertions;
using Moq;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

public class ThreeWayMatchingServiceTests
{
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid PurchaseOrderId = Guid.NewGuid();
    private static readonly Guid GoodsReceiptId = Guid.NewGuid();

    [Fact]
    public async Task MatchAsync_Should_ReturnNotMatched_When_NoPurchaseOrderLinked()
    {
        var service = new ThreeWayMatchingService(Mock.Of<IPurchaseDocumentValidationService>());

        var result = await service.MatchAsync(null, null, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.NotMatched);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnMatched_When_ApprovedOrderSameSupplierAndTotalWithinTolerance()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(true, SupplierId, "Approved", 100m));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, null, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Matched);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_TotalDiffers()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(true, SupplierId, "Approved", 100m));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, null, SupplierId, 150m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_SupplierMismatch()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(true, Guid.NewGuid(), "Approved", 100m));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, null, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_PurchaseOrderDoesNotExist()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(false, null, null, 0m));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, null, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_GoodsReceiptNotReceived()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(true, SupplierId, "Approved", 100m));
        mock.Setup(m => m.GetGoodsReceiptAsync(GoodsReceiptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GoodsReceiptValidationResult(true, PurchaseOrderId, "Submitted"));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, GoodsReceiptId, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnMatched_When_GoodsReceiptReceivedAndLinkedToSamePurchaseOrder()
    {
        var mock = new Mock<IPurchaseDocumentValidationService>();
        mock.Setup(m => m.GetPurchaseOrderAsync(PurchaseOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PurchaseOrderValidationResult(true, SupplierId, "Approved", 100m));
        mock.Setup(m => m.GetGoodsReceiptAsync(GoodsReceiptId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GoodsReceiptValidationResult(true, PurchaseOrderId, "Received"));
        var service = new ThreeWayMatchingService(mock.Object);

        var result = await service.MatchAsync(PurchaseOrderId, GoodsReceiptId, SupplierId, 100m, CancellationToken.None);

        result.Should().Be(SupplierInvoiceMatchStatus.Matched);
    }
}
