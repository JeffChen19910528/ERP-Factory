using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Promotions.Commands.ActivatePromotion;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Moq;
using Xunit;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;
using IPromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises ActivatePromotionCommandHandler's three activation paths: (1) Version 1 of a brand-new Code
/// creates-and-activates a new RuleDefinition; (2) Version &gt; 1 (PreviousVersionId set) calls Rule
/// Engine's own CreateNewVersion against the prior version's RuleDefinitionId, then Update, then Activate;
/// (3) a plain re-activation (RuleDefinitionId already attached, record was Deactivated) merely
/// re-activates the same RuleDefinition. Mirrors ActivateCustomerPriceCommandHandlerTests' own style -
/// IPromotionRuleEngineService is mocked (Moq), no real HTTP call is made.
/// </summary>
public class ActivatePromotionCommandHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly DateOnly EffectiveFrom = new(2026, 1, 1);

    private static PromotionAggregate CreatePercentagePromotion(string code = "SUMMER10", int priority = 5) =>
        PromotionAggregate.Create(
            TenantId, CompanyId, code, "Summer Sale", PromotionType.Percentage, 10m, null, null, EffectiveFrom, null, priority,
            null, null, null, null, ActorId);

    private static (Mock<IPromotionRepository> Repository, Mock<IPromotionRuleEngineService> RuleEngine,
        Mock<IUnitOfWork> UnitOfWork, Mock<ICurrentUserContext> CurrentUser) BuildMocks()
    {
        var repository = new Mock<IPromotionRepository>();
        var ruleEngine = new Mock<IPromotionRuleEngineService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);
        return (repository, ruleEngine, unitOfWork, currentUser);
    }

    [Fact]
    public async Task Handle_Should_CreateAndActivateRule_OnFirstActivation_OfVersionOne()
    {
        var promotion = CreatePercentagePromotion();
        var newRuleDefinitionId = Guid.NewGuid();

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(promotion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(promotion);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), "Sales.Promotion", 5, EffectiveFrom, null,
                It.IsAny<IReadOnlyCollection<PromotionRuleCondition>>(), "SetValue", "DiscountPercentage", "10", It.IsAny<CancellationToken>()))
            .ReturnsAsync(newRuleDefinitionId);

        var handler = new ActivatePromotionCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivatePromotionCommand(promotion.Id), CancellationToken.None);

        promotion.RuleDefinitionId.Should().Be(newRuleDefinitionId);
        ruleEngine.Verify(r => r.CreateNewVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_UseDefaultAlwaysTrueCondition_When_NoEligibilityScoped()
    {
        var promotion = CreatePercentagePromotion();

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(promotion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(promotion);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
                It.Is<IReadOnlyCollection<PromotionRuleCondition>>(c =>
                    c.Count == 1 && c.Single().Field == "CustomerId" && c.Single().Operator == PromotionRuleOperator.NotEquals),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var handler = new ActivatePromotionCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivatePromotionCommand(promotion.Id), CancellationToken.None);

        ruleEngine.VerifyAll();
    }

    [Fact]
    public async Task Handle_Should_VersionRuleDefinition_When_FirstActivation_OfVersionGreaterThanOne()
    {
        var sourcePromotion = CreatePercentagePromotion(code: "SUMMER10");
        sourcePromotion.Activate(ActorId);
        var sourceRuleDefinitionId = Guid.NewGuid();
        sourcePromotion.AttachRuleDefinition(sourceRuleDefinitionId, ActorId);

        var newVersion = sourcePromotion.CreateNewVersion(ActorId);
        newVersion.Update("Summer Sale v2", PromotionType.Percentage, 15m, null, null, EffectiveFrom, null, 5, null, null, null, null, ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(newVersion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(newVersion);
        repository.Setup(r => r.GetByIdAsync(sourcePromotion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(sourcePromotion);

        var newRuleDefinitionId = Guid.NewGuid();
        ruleEngine.Setup(r => r.CreateNewVersionAsync(sourceRuleDefinitionId, It.IsAny<CancellationToken>())).ReturnsAsync(newRuleDefinitionId);
        ruleEngine.Setup(r => r.UpdateAsync(
                newRuleDefinitionId, newVersion.Name, "Sales.Promotion", 5, EffectiveFrom, null,
                It.IsAny<IReadOnlyCollection<PromotionRuleCondition>>(), "SetValue", "DiscountPercentage", "15", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        ruleEngine.Setup(r => r.ActivateAsync(newRuleDefinitionId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new ActivatePromotionCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivatePromotionCommand(newVersion.Id), CancellationToken.None);

        newVersion.RuleDefinitionId.Should().Be(newRuleDefinitionId);
        ruleEngine.Verify(r => r.CreateAndActivateRuleAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
            It.IsAny<IReadOnlyCollection<PromotionRuleCondition>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_OnlyReActivateExistingRule_When_AlreadyLinkedFromPriorActivation()
    {
        var promotion = CreatePercentagePromotion();
        promotion.Activate(ActorId);
        var existingRuleDefinitionId = Guid.NewGuid();
        promotion.AttachRuleDefinition(existingRuleDefinitionId, ActorId);
        promotion.Deactivate(ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(promotion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(promotion);

        var handler = new ActivatePromotionCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivatePromotionCommand(promotion.Id), CancellationToken.None);

        ruleEngine.Verify(r => r.ActivateAsync(existingRuleDefinitionId, It.IsAny<CancellationToken>()), Times.Once);
        ruleEngine.Verify(r => r.CreateAndActivateRuleAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
            It.IsAny<IReadOnlyCollection<PromotionRuleCondition>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        promotion.RuleDefinitionId.Should().Be(existingRuleDefinitionId);
    }

    [Fact]
    public async Task Handle_Should_BuildBuyXGetYAction_And_QuantityCondition()
    {
        var promotion = PromotionAggregate.Create(
            TenantId, CompanyId, "BUY3GET1", "Buy 3 Get 1", PromotionType.BuyXGetY, null, 3, 1, EffectiveFrom, null, 5,
            null, null, null, null, ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(promotion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(promotion);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
                It.Is<IReadOnlyCollection<PromotionRuleCondition>>(c =>
                    c.Any(x => x.Field == "Quantity" && x.Operator == PromotionRuleOperator.GreaterThanOrEqual && x.Value == "4")),
                "BuyXGetY", "FreeGoods", "3:1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var handler = new ActivatePromotionCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivatePromotionCommand(promotion.Id), CancellationToken.None);

        ruleEngine.VerifyAll();
    }
}
