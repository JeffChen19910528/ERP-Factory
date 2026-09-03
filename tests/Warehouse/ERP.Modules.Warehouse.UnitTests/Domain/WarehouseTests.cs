using ERP.Modules.Warehouse.Domain.Warehouses;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using WarehouseAggregate = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;

namespace ERP.Modules.Warehouse.UnitTests.Domain;

public class WarehouseTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static WarehouseAggregate CreateWarehouse() =>
        WarehouseAggregate.Create(TenantId, CompanyId, "wh-001", "Main Warehouse", WarehouseType.Main, ActorId);

    [Fact]
    public void Create_Should_CreateDraftWarehouse()
    {
        var warehouse = CreateWarehouse();

        warehouse.Code.Should().Be("WH-001");
        warehouse.Status.Should().Be(WarehouseStatus.Draft);
        warehouse.IsDefault.Should().BeFalse();
        warehouse.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "WarehouseCreated");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var warehouse = CreateWarehouse();

        warehouse.Activate(ActorId);
        warehouse.Status.Should().Be(WarehouseStatus.Active);
        warehouse.CanFulfill().Should().BeTrue();

        warehouse.Deactivate(ActorId);
        warehouse.Status.Should().Be(WarehouseStatus.Inactive);

        warehouse.Archive(ActorId);
        warehouse.Status.Should().Be(WarehouseStatus.Archived);
        warehouse.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void MarkAsDefault_Should_Throw_When_NotActive()
    {
        var warehouse = CreateWarehouse();

        var act = () => warehouse.MarkAsDefault(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkAsDefault_Should_SetFlag_When_Active()
    {
        var warehouse = CreateWarehouse();
        warehouse.Activate(ActorId);

        warehouse.MarkAsDefault(ActorId);

        warehouse.IsDefault.Should().BeTrue();
    }

    [Fact]
    public void Deactivate_Should_Throw_When_IsDefault()
    {
        var warehouse = CreateWarehouse();
        warehouse.Activate(ActorId);
        warehouse.MarkAsDefault(ActorId);

        var act = () => warehouse.Deactivate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_IS_DEFAULT");
    }

    [Fact]
    public void AddZone_Should_Throw_When_CodeDuplicated()
    {
        var warehouse = CreateWarehouse();
        warehouse.AddZone("A1", "Zone A1", ActorId);

        var act = () => warehouse.AddZone("A1", "Zone A1 Duplicate", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "WAREHOUSE_ZONE_CODE_DUPLICATE");
    }

    [Fact]
    public void AddZone_Should_AddZone()
    {
        var warehouse = CreateWarehouse();

        warehouse.AddZone("A1", "Zone A1", ActorId);

        warehouse.Zones.Should().ContainSingle(z => z.Code == "A1");
    }
}
