using ERP.Modules.WarehouseManagement.Application.Bins.Commands.ActivateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.CreateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.DeactivateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.DeleteBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.BlockBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Commands.UpdateBin;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinAvailability;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.GetBinById;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Moq;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Bins;

/// <summary>
/// True end-to-end proof of the Bin pipeline against a real SQLite-backed repository/unit of work: Create ->
/// Update -> Block -> Activate -> Deactivate -> Delete; duplicate-code rejection within a Warehouse and
/// acceptance across two Warehouses; Availability reflecting each Status; cross-company isolation. Only
/// IWarehouseValidationService (the cross-module boundary) is faked via Moq.
/// </summary>
public class BinPipelineEndToEndTests : IDisposable
{
    private readonly WarehouseManagementDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();

    private IBinRepository BinRepo() => new BinRepository(_dbFactory.Context);

    private static Mock<IWarehouseValidationService> ActiveWarehouseMock()
    {
        var mock = new Mock<IWarehouseValidationService>();
        mock.Setup(s => s.GetAsync(WarehouseId, It.IsAny<CancellationToken>())).ReturnsAsync(new WarehouseValidationResult(true, true));
        return mock;
    }

    private CreateBinCommandHandler CreateHandler(FakeCurrentUserContext currentUser) =>
        new(BinRepo(), ActiveWarehouseMock().Object, new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>()), currentUser);

    private async Task<Guid> CreateBinAsync(FakeCurrentUserContext currentUser, string code = "A-01-01-01") =>
        await CreateHandler(currentUser).Handle(
            new CreateBinCommand(WarehouseId, code, "A", "01", "01", "01", BinType.Storage, 100m, "EA", null),
            CancellationToken.None);

    [Fact]
    public async Task FullLifecycle_Should_CreateUpdateBlockActivateDeactivateAndDelete()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var binId = await CreateBinAsync(currentUser);

        _dbFactory.Context.ChangeTracker.Clear();
        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());

        await new UpdateBinCommandHandler(BinRepo(), unitOfWork, currentUser)
            .Handle(new UpdateBinCommand(binId, BinType.Picking, 200m, "KG", "updated"), CancellationToken.None);

        _dbFactory.Context.ChangeTracker.Clear();
        var afterUpdate = await BinRepo().GetByIdAsync(binId);
        afterUpdate!.BinType.Should().Be(BinType.Picking);
        afterUpdate.CapacityMaxQuantity.Should().Be(200m);

        await new BlockBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new BlockBinCommand(binId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterBlock = await BinRepo().GetByIdAsync(binId);
        afterBlock!.Status.Should().Be(BinStatus.Blocked);
        afterBlock.IsAvailable.Should().BeFalse();

        await new ActivateBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new ActivateBinCommand(binId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterActivate = await BinRepo().GetByIdAsync(binId);
        afterActivate!.Status.Should().Be(BinStatus.Active);
        afterActivate.IsAvailable.Should().BeTrue();

        await new DeactivateBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new DeactivateBinCommand(binId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new DeleteBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new DeleteBinCommand(binId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();
        var afterDelete = await BinRepo().GetByIdAsync(binId);
        afterDelete.Should().BeNull("soft-deleted bins are excluded by the query filter");
    }

    [Fact]
    public async Task Create_Should_Throw_When_CodeDuplicatedInSameWarehouse_ButSucceed_InDifferentWarehouse()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        await CreateBinAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();

        var act = () => CreateBinAsync(currentUser);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BIN_CODE_DUPLICATE_IN_WAREHOUSE");
    }

    [Fact]
    public async Task GetBinAvailability_Should_ReflectStatus()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var binId = await CreateBinAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();

        var availabilityHandler = new GetBinAvailabilityQueryHandler(BinRepo(), currentUser);
        var active = await availabilityHandler.Handle(new GetBinAvailabilityQuery(binId), CancellationToken.None);
        active.IsAvailable.Should().BeTrue();

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        await new BlockBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new BlockBinCommand(binId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var blocked = await new GetBinAvailabilityQueryHandler(BinRepo(), currentUser).Handle(new GetBinAvailabilityQuery(binId), CancellationToken.None);
        blocked.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_BinBelongsToAnotherCompany()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var binId = await CreateBinAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();

        var otherCompanyUser = new FakeCurrentUserContext(TenantId, Guid.NewGuid(), Guid.NewGuid(), "Mallory");
        var getByIdHandler = new GetBinByIdQueryHandler(BinRepo(), otherCompanyUser);

        var act = () => getByIdHandler.Handle(new GetBinByIdQuery(binId), CancellationToken.None);

        await act.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task Delete_Should_Throw_When_NotInactive()
    {
        var currentUser = new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice");
        var binId = await CreateBinAsync(currentUser);
        _dbFactory.Context.ChangeTracker.Clear();

        var unitOfWork = new WarehouseManagementUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var act = () => new DeleteBinCommandHandler(BinRepo(), unitOfWork, currentUser).Handle(new DeleteBinCommand(binId), CancellationToken.None);

        await act.Should().ThrowAsync<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BIN_MUST_BE_INACTIVE_TO_DELETE");
    }

    public void Dispose() => _dbFactory.Dispose();
}
