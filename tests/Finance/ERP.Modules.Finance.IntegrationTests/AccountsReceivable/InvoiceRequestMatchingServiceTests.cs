using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Domain.AccountsReceivable;
using FluentAssertions;
using Moq;

namespace ERP.Modules.Finance.IntegrationTests.AccountsReceivable;

public class InvoiceRequestMatchingServiceTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid InvoiceRequestId = Guid.NewGuid();

    [Fact]
    public async Task MatchAsync_Should_ReturnNotMatched_When_NoInvoiceRequestLinked()
    {
        var service = new InvoiceRequestMatchingService(Mock.Of<ISalesDocumentValidationService>());

        var result = await service.MatchAsync(null, CustomerId, 100m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.NotMatched);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnMatched_When_ApprovedAndSameCustomerAndTotalWithinTolerance()
    {
        var mock = new Mock<ISalesDocumentValidationService>();
        mock.Setup(m => m.GetInvoiceRequestAsync(InvoiceRequestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvoiceRequestValidationResult(true, CustomerId, "Approved", 100m));
        var service = new InvoiceRequestMatchingService(mock.Object);

        var result = await service.MatchAsync(InvoiceRequestId, CustomerId, 100m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.Matched);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_TotalDiffers()
    {
        var mock = new Mock<ISalesDocumentValidationService>();
        mock.Setup(m => m.GetInvoiceRequestAsync(InvoiceRequestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvoiceRequestValidationResult(true, CustomerId, "Approved", 100m));
        var service = new InvoiceRequestMatchingService(mock.Object);

        var result = await service.MatchAsync(InvoiceRequestId, CustomerId, 150m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_CustomerMismatch()
    {
        var mock = new Mock<ISalesDocumentValidationService>();
        mock.Setup(m => m.GetInvoiceRequestAsync(InvoiceRequestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvoiceRequestValidationResult(true, Guid.NewGuid(), "Approved", 100m));
        var service = new InvoiceRequestMatchingService(mock.Object);

        var result = await service.MatchAsync(InvoiceRequestId, CustomerId, 100m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_InvoiceRequestDoesNotExist()
    {
        var mock = new Mock<ISalesDocumentValidationService>();
        mock.Setup(m => m.GetInvoiceRequestAsync(InvoiceRequestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvoiceRequestValidationResult(false, null, null, 0m));
        var service = new InvoiceRequestMatchingService(mock.Object);

        var result = await service.MatchAsync(InvoiceRequestId, CustomerId, 100m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.Variance);
    }

    [Fact]
    public async Task MatchAsync_Should_ReturnVariance_When_InvoiceRequestNotApproved()
    {
        var mock = new Mock<ISalesDocumentValidationService>();
        mock.Setup(m => m.GetInvoiceRequestAsync(InvoiceRequestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InvoiceRequestValidationResult(true, CustomerId, "Submitted", 100m));
        var service = new InvoiceRequestMatchingService(mock.Object);

        var result = await service.MatchAsync(InvoiceRequestId, CustomerId, 100m, CancellationToken.None);

        result.Should().Be(CustomerInvoiceMatchStatus.Variance);
    }
}
