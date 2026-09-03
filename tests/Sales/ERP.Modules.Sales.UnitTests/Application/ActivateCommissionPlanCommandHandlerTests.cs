using ERP.Modules.Sales.Application.CommissionPlans.Commands.ActivateCommissionPlan;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Domain.CommissionPlans;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Moq;
using Xunit;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using ICommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// Exercises ActivateCommissionPlanCommandHandler's three activation paths, mirroring
/// ActivatePromotionCommandHandlerTests' own style - ICommissionRuleEngineService is mocked (Moq), no
/// real HTTP call is made.
/// </summary>
public class ActivateCommissionPlanCommandHandlerTests
{
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly DateOnly EffectiveFrom = new(2026, 1, 1);

    private static readonly CommissionRateTier[] Tiers = [new(0m, 10000m, 2m), new(10000m, null, 3m)];

    private static CommissionPlanAggregate CreatePlan(string code = "STANDARD", int priority = 5) =>
        CommissionPlanAggregate.Create(TenantId, CompanyId, code, "Standard Plan", null, null, EffectiveFrom, null, priority, Tiers, ActorId);

    private static (Mock<ICommissionPlanRepository> Repository, Mock<ICommissionRuleEngineService> RuleEngine,
        Mock<IUnitOfWork> UnitOfWork, Mock<ICurrentUserContext> CurrentUser) BuildMocks()
    {
        var repository = new Mock<ICommissionPlanRepository>();
        var ruleEngine = new Mock<ICommissionRuleEngineService>();
        var unitOfWork = new Mock<IUnitOfWork>();
        var currentUser = new Mock<ICurrentUserContext>();
        currentUser.SetupGet(c => c.UserId).Returns(ActorId);
        return (repository, ruleEngine, unitOfWork, currentUser);
    }

    [Fact]
    public async Task Handle_Should_CreateAndActivateRule_OnFirstActivation_OfVersionOne_WithOneActionPerTier()
    {
        var plan = CreatePlan();
        var newRuleDefinitionId = Guid.NewGuid();

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(plan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(plan);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), "Sales.Commission", 5, EffectiveFrom, null,
                It.IsAny<IReadOnlyCollection<CommissionRuleCondition>>(),
                It.Is<IReadOnlyCollection<CommissionRuleActionInput>>(a => a.Count == 2 && a.All(x => x.ActionType == "CommissionTier")),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(newRuleDefinitionId);

        var handler = new ActivateCommissionPlanCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCommissionPlanCommand(plan.Id), CancellationToken.None);

        plan.RuleDefinitionId.Should().Be(newRuleDefinitionId);
        ruleEngine.Verify(r => r.CreateNewVersionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_UseDefaultAlwaysTrueCondition_When_NoEligibilityScoped()
    {
        var plan = CreatePlan();

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(plan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(plan);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
                It.Is<IReadOnlyCollection<CommissionRuleCondition>>(c =>
                    c.Count == 1 && c.Single().Field == "SalespersonId" && c.Single().Operator == CommissionRuleOperator.NotEquals),
                It.IsAny<IReadOnlyCollection<CommissionRuleActionInput>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var handler = new ActivateCommissionPlanCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCommissionPlanCommand(plan.Id), CancellationToken.None);

        ruleEngine.VerifyAll();
    }

    [Fact]
    public async Task Handle_Should_UseSalespersonIdEquals_When_Scoped()
    {
        var salespersonId = Guid.NewGuid();
        var plan = CommissionPlanAggregate.Create(
            TenantId, CompanyId, "SCOPED", "Scoped Plan", salespersonId, null, EffectiveFrom, null, 5, Tiers, ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(plan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(plan);
        ruleEngine.Setup(r => r.CreateAndActivateRuleAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
                It.Is<IReadOnlyCollection<CommissionRuleCondition>>(c =>
                    c.Count == 1 && c.Single().Field == "SalespersonId" && c.Single().Operator == CommissionRuleOperator.Equals
                    && c.Single().Value == salespersonId.ToString()),
                It.IsAny<IReadOnlyCollection<CommissionRuleActionInput>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());

        var handler = new ActivateCommissionPlanCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCommissionPlanCommand(plan.Id), CancellationToken.None);

        ruleEngine.VerifyAll();
    }

    [Fact]
    public async Task Handle_Should_VersionRuleDefinition_When_FirstActivation_OfVersionGreaterThanOne()
    {
        var sourcePlan = CreatePlan(code: "STANDARD");
        sourcePlan.Activate(ActorId);
        var sourceRuleDefinitionId = Guid.NewGuid();
        sourcePlan.AttachRuleDefinition(sourceRuleDefinitionId, ActorId);

        var newVersion = sourcePlan.CreateNewVersion(ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(newVersion.Id, It.IsAny<CancellationToken>())).ReturnsAsync(newVersion);
        repository.Setup(r => r.GetByIdAsync(sourcePlan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(sourcePlan);

        var newRuleDefinitionId = Guid.NewGuid();
        ruleEngine.Setup(r => r.CreateNewVersionAsync(sourceRuleDefinitionId, It.IsAny<CancellationToken>())).ReturnsAsync(newRuleDefinitionId);
        ruleEngine.Setup(r => r.UpdateAsync(
                newRuleDefinitionId, newVersion.Name, "Sales.Commission", newVersion.Priority, EffectiveFrom, null,
                It.IsAny<IReadOnlyCollection<CommissionRuleCondition>>(), It.IsAny<IReadOnlyCollection<CommissionRuleActionInput>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        ruleEngine.Setup(r => r.ActivateAsync(newRuleDefinitionId, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var handler = new ActivateCommissionPlanCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCommissionPlanCommand(newVersion.Id), CancellationToken.None);

        newVersion.RuleDefinitionId.Should().Be(newRuleDefinitionId);
        ruleEngine.Verify(r => r.CreateAndActivateRuleAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<DateOnly?>(), It.IsAny<DateOnly?>(),
            It.IsAny<IReadOnlyCollection<CommissionRuleCondition>>(), It.IsAny<IReadOnlyCollection<CommissionRuleActionInput>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_OnlyReActivateExistingRule_When_AlreadyLinkedFromPriorActivation()
    {
        var plan = CreatePlan();
        plan.Activate(ActorId);
        var existingRuleDefinitionId = Guid.NewGuid();
        plan.AttachRuleDefinition(existingRuleDefinitionId, ActorId);
        plan.Deactivate(ActorId);

        var (repository, ruleEngine, unitOfWork, currentUser) = BuildMocks();
        repository.Setup(r => r.GetByIdAsync(plan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(plan);

        var handler = new ActivateCommissionPlanCommandHandler(repository.Object, ruleEngine.Object, unitOfWork.Object, currentUser.Object);

        await handler.Handle(new ActivateCommissionPlanCommand(plan.Id), CancellationToken.None);

        ruleEngine.Verify(r => r.ActivateAsync(existingRuleDefinitionId, It.IsAny<CancellationToken>()), Times.Once);
        plan.RuleDefinitionId.Should().Be(existingRuleDefinitionId);
    }
}
