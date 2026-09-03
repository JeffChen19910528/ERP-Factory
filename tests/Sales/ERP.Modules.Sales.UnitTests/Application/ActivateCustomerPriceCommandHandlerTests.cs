using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.CustomerPrices.Commands.ActivateCustomerPrice;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Moq;
using Xunit;
using CustomerPriceAggregate = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using CustomerPricingType = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPricingType;
using ICustomerPriceRepository = global::ERP.Modules.Sales.Domain.CustomerPrices.ICustomerPriceRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises the Rule Engine integration's activation-time half: ActivateCustomerPriceCommandHandler
/// must create-and-activate a mirrored RuleDefinition on first Activation, and merely re-activate the
/// same RuleDefinitionId on a subsequent Activation (after a prior Deactivate) rather than creating a
/// duplicate. Uses a mocked ICustomerPricingRuleEngineService (Moq) so no real HTTP call to Rule Engine
/// is made - the same style CreateInvoiceRequestCommandHandlerTests established for cross-aggregate ports.
/// </summary>
public class ActivateCustomerPriceCommandHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private static readonly Guid CurrencyId = Guid.NewGuid();

    private static CustomerPriceAggregate CreateFixedPriceCustomerPrice() =>
        CustomerPriceAggregate.Create(
            TenantId, CompanyId, CustomerId, ProductId, CurrencyId, CustomerPricingType.FixedPrice, 75m, null,
            minQuantity: 10, new DateOnly(2026, 1, 1), null, priority: 5, ActorId);

    private static (Mock<ICustomerPriceRepository> Repository, Mock<ICustomerPricingRuleEngineService> RuleEngine,
        Mock<IUnitOfWork> UnitOfWork, Mock<ICurrentUserContext> CurrentUser) BuildMocks()
    {
        var repository = new Mock<ICustomerPriceRepository>();
        var ruleEngine = new Mock<ICustomerPricingRuleEngineService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);
        return (repository, ruleEngine, unitOfWork, currentUser);
    }

    [Fact]
    public async Task Handle_Should_CreateAndActivateRule_OnFirstActivation()
    {
        var customerPrice = CreateFixedPriceCustomerPrice();
        var newRuleDefinitionId = Guid.NewGuid();

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(customerPrice.Id, It.IsAny<CancellationToken>())).ReturnsAsync(customerPrice);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), "Sales.CustomerPricing", 5, customerPrice.EffectiveFrom, customerPrice.EffectiveTo,
                It.Is<IReadOnlyCollection<CustomerPricingRuleCondition>>(conditions =>
                    conditions.Any(c => c.Field == "CustomerId" && c.Operator == CustomerPricingRuleOperator.Equals && c.Value == CustomerId.ToString()) &&
                    conditions.Any(c => c.Field == "ProductId" && c.Operator == CustomerPricingRuleOperator.Equals && c.Value == ProductId.ToString()) &&
                    conditions.Any(c => c.Field == "CurrencyId" && c.Operator == CustomerPricingRuleOperator.Equals && c.Value == CurrencyId.ToString()) &&
                    conditions.Any(c => c.Field == "Quantity" && c.Operator == CustomerPricingRuleOperator.GreaterThanOrEqual && c.Value == "10")),
                "SetValue", "UnitPrice", "75", It.IsAny<CancellationToken>()))
            .ReturnsAsync(newRuleDefinitionId);

        var handler = new ActivateCustomerPriceCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCustomerPriceCommand(customerPrice.Id), CancellationToken.None);

        customerPrice.RuleDefinitionId.Should().Be(newRuleDefinitionId);
        ruleEngine.Verify(r => r.ActivateAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never,
            "CreateAndActivateRuleAsync already activates the new rule internally");
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_OnlyReActivateExistingRule_When_AlreadyLinkedFromPriorActivation()
    {
        var customerPrice = CreateFixedPriceCustomerPrice();
        customerPrice.Activate(ActorId);
        var existingRuleDefinitionId = Guid.NewGuid();
        customerPrice.AttachRuleDefinition(existingRuleDefinitionId, ActorId);
        customerPrice.Deactivate(ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(customerPrice.Id, It.IsAny<CancellationToken>())).ReturnsAsync(customerPrice);

        var handler = new ActivateCustomerPriceCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCustomerPriceCommand(customerPrice.Id), CancellationToken.None);

        ruleEngine.Verify(r => r.ActivateAsync(existingRuleDefinitionId, It.IsAny<CancellationToken>()), Times.Once);
        ruleEngine.Verify(r => r.CreateAndActivateRuleAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
            It.IsAny<IReadOnlyCollection<CustomerPricingRuleCondition>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        customerPrice.RuleDefinitionId.Should().Be(existingRuleDefinitionId);
    }
}
