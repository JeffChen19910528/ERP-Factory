using ERP.Modules.Finance.Application.Accounts.Commands.ActivateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.CloseAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.DeactivateAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.ReparentAccount;
using ERP.Modules.Finance.Application.Accounts.Commands.UpdateAccount;
using ERP.Modules.Finance.Application.Accounts.Queries.GetAccountById;
using ERP.Modules.Finance.Application.Accounts.Queries.GetAccountTree;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.IntegrationTests.Accounts;

/// <summary>
/// True end-to-end proof of the Account pipeline against a real SQLite-backed repository/unit of work:
/// Create -> Update -> Reparent -> Deactivate -> Activate -> Close full lifecycle; duplicate-Code rejection
/// scoped per Company; Group/Type mismatch rejection; Group/Parent mismatch rejection; Closed-immutability
/// across every mutating command; Account Tree assembly across a 3-level hierarchy.
/// </summary>
public class AccountPipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    private IAccountRepository AccountRepo() => new AccountRepository(_dbFactory.Context);

    private static Mock<ICurrencyValidationService> NoCurrencyMock() => new();

    private CreateAccountCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(AccountRepo(), NoCurrencyMock().Object, new FinanceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), currentUser);

    private async Task<Guid> CreateAccountAsync(
        FakeCurrentUserContext currentUser, string code = "1000", AccountGroup group = AccountGroup.Asset,
        AccountCategory category = AccountCategory.CurrentAsset, AccountType type = AccountType.Cash, Guid? parentAccountId = null) =>
        await CreateHandler(currentUser).Handle(
            new CreateAccountCommand(code, "Account " + code, group, category, type, parentAccountId, true, null, EffectiveDate, null),
            CancellationToken.None);

    [Fact]
    public async Task FullLifecycle_Should_CreateUpdateReparentDeactivateActivateAndClose()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var parentId = await CreateAccountAsync(currentUser, code: "1000");
        _dbFactory.Context.ChangeTracker.Clear();
        var accountId = await CreateAccountAsync(currentUser, code: "1100");
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new FinanceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new UpdateAccountCommandHandler(AccountRepo(), NoCurrencyMock().Object, unitOfWork, currentUser)
            .Handle(
                new UpdateAccountCommand(accountId, "Petty Cash", AccountCategory.FixedAsset, AccountType.MachineryEquipment, false, null, "updated"),
                CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterUpdate = await AccountRepo().GetByIdAsync(accountId);
        afterUpdate!.AccountName.Should().Be("Petty Cash");
        afterUpdate.AccountCategory.Should().Be(AccountCategory.FixedAsset);
        afterUpdate.AccountType.Should().Be(AccountType.MachineryEquipment);

        await new ReparentAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new ReparentAccountCommand(accountId, parentId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterReparent = await AccountRepo().GetByIdAsync(accountId);
        afterReparent!.ParentAccountId.Should().Be(parentId);

        await new DeactivateAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new DeactivateAccountCommand(accountId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterDeactivate = await AccountRepo().GetByIdAsync(accountId);
        afterDeactivate!.Status.Should().Be(AccountStatus.Inactive);

        await new ActivateAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new ActivateAccountCommand(accountId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterActivate = await AccountRepo().GetByIdAsync(accountId);
        afterActivate!.Status.Should().Be(AccountStatus.Active);

        await new CloseAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new CloseAccountCommand(accountId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterClose = await AccountRepo().GetByIdAsync(accountId);
        afterClose!.Status.Should().Be(AccountStatus.Closed);
        afterClose.ClosingDate.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_Should_Throw_When_CodeDuplicatedInSameCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await CreateAccountAsync(currentUser, code: "1000");
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateAccountAsync(currentUser, code: "1000");

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CODE_ALREADY_EXISTS");
    }

    [Fact]
    public async Task Create_Should_Throw_When_CategoryGroupMismatch()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var act = () => CreateAccountAsync(
            currentUser, code: "2000", group: AccountGroup.Asset, category: AccountCategory.CurrentLiability, type: AccountType.AccountsPayable);

        await act.Should().ThrowAsync<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_CATEGORY_GROUP_MISMATCH");
    }

    [Fact]
    public async Task Create_Should_Throw_When_TypeCategoryMismatch()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");

        var act = () => CreateAccountAsync(
            currentUser, code: "2000", group: AccountGroup.Liability, category: AccountCategory.CurrentLiability, type: AccountType.Cash);

        await act.Should().ThrowAsync<DomainException>().Where(e => e.ErrorCode == "ACCOUNT_TYPE_CATEGORY_MISMATCH");
    }

    [Fact]
    public async Task Create_Should_Throw_When_GroupMismatchesParent()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var parentId = await CreateAccountAsync(
            currentUser, code: "1000", group: AccountGroup.Asset, category: AccountCategory.CurrentAsset, type: AccountType.Cash);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateAccountAsync(
            currentUser, code: "2000", group: AccountGroup.Liability, category: AccountCategory.CurrentLiability,
            type: AccountType.AccountsPayable, parentAccountId: parentId);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_GROUP_MUST_MATCH_PARENT");
    }

    [Fact]
    public async Task EveryMutatingCommand_Should_Throw_When_AccountClosed()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var accountId = await CreateAccountAsync(currentUser, code: "1000");
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new FinanceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new CloseAccountCommandHandler(AccountRepo(), unitOfWork, currentUser).Handle(new CloseAccountCommand(accountId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var updateAct = () => new UpdateAccountCommandHandler(AccountRepo(), NoCurrencyMock().Object, unitOfWork, currentUser)
            .Handle(
                new UpdateAccountCommand(accountId, "New Name", AccountCategory.CurrentAsset, AccountType.Cash, true, null, null),
                CancellationToken.None);
        await updateAct.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");

        var reparentAct = () => new ReparentAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new ReparentAccountCommand(accountId, null), CancellationToken.None);
        await reparentAct.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");

        var activateAct = () => new ActivateAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new ActivateAccountCommand(accountId), CancellationToken.None);
        await activateAct.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");

        var deactivateAct = () => new DeactivateAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new DeactivateAccountCommand(accountId), CancellationToken.None);
        await deactivateAct.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");

        var closeAct = () => new CloseAccountCommandHandler(AccountRepo(), unitOfWork, currentUser)
            .Handle(new CloseAccountCommand(accountId), CancellationToken.None);
        await closeAct.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "ACCOUNT_CLOSED_IMMUTABLE");
    }

    [Fact]
    public async Task GetAccountTree_Should_AssembleThreeLevelHierarchy()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var rootId = await CreateAccountAsync(currentUser, code: "1000");
        _dbFactory.Context.ChangeTracker.Clear();
        var childId = await CreateAccountAsync(currentUser, code: "1100", parentAccountId: rootId);
        _dbFactory.Context.ChangeTracker.Clear();
        var grandchildId = await CreateAccountAsync(currentUser, code: "1110", parentAccountId: childId);
        _dbFactory.Context.ChangeTracker.Clear();

        var treeHandler = new GetAccountTreeQueryHandler(AccountRepo(), currentUser);
        var tree = await treeHandler.Handle(new GetAccountTreeQuery(null), CancellationToken.None);

        var root = tree.Should().ContainSingle(n => n.Id == rootId).Subject;
        root.Children.Should().ContainSingle(n => n.Id == childId);
        root.Children.Single().Children.Should().ContainSingle(n => n.Id == grandchildId);
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_AccountBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var accountId = await CreateAccountAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetAccountByIdQueryHandler(AccountRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetAccountByIdQuery(accountId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    public void Dispose() => _dbFactory.Dispose();
}
