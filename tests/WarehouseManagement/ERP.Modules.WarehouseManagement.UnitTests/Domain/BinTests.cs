using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.WarehouseManagement.UnitTests.Domain;

public class BinTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid WarehouseId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Bin CreateBin(decimal? capacity = null) =>
        Bin.Create(TenantId, CompanyId, WarehouseId, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, capacity, "EA", null, ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus_And_BeAvailable()
    {
        var bin = CreateBin();

        bin.Status.Should().Be(BinStatus.Active);
        bin.IsAvailable.Should().BeTrue();
        bin.CompanyId.Should().Be(CompanyId);
        bin.WarehouseId.Should().Be(WarehouseId);
    }

    [Fact]
    public void Create_Should_Throw_When_WarehouseIdEmpty()
    {
        var act = () => Bin.Create(TenantId, CompanyId, Guid.Empty, "A-01-01-01", "A", "01", "01", "01", BinType.Storage, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BIN_WAREHOUSE_REQUIRED");
    }

    [Theory]
    [InlineData("", "A", "01", "01", "01", "BIN_CODE_REQUIRED")]
    [InlineData("A-01-01-01", "", "01", "01", "01", "BIN_ZONE_CODE_REQUIRED")]
    [InlineData("A-01-01-01", "A", "", "01", "01", "BIN_AISLE_CODE_REQUIRED")]
    [InlineData("A-01-01-01", "A", "01", "", "01", "BIN_RACK_CODE_REQUIRED")]
    [InlineData("A-01-01-01", "A", "01", "01", "", "BIN_SHELF_CODE_REQUIRED")]
    public void Create_Should_Throw_When_RequiredFieldMissing(
        string code, string zone, string aisle, string rack, string shelf, string expectedErrorCode)
    {
        var act = () => Bin.Create(TenantId, CompanyId, WarehouseId, code, zone, aisle, rack, shelf, BinType.Storage, null, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == expectedErrorCode);
    }

    [Fact]
    public void Create_Should_Throw_When_CapacityNotPositive()
    {
        var act = () => CreateBin(capacity: -1);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BIN_CAPACITY_MUST_BE_POSITIVE");
    }

    [Fact]
    public void Update_Should_ChangeTypeCapacityAndRemark_ButNotLocationOrCode()
    {
        var bin = CreateBin();

        bin.Update(BinType.Picking, 100m, "KG", "updated remark", ActorId);

        bin.BinType.Should().Be(BinType.Picking);
        bin.CapacityMaxQuantity.Should().Be(100m);
        bin.CapacityUnitOfMeasure.Should().Be("KG");
        bin.Remark.Should().Be("updated remark");
        bin.Code.Should().Be("A-01-01-01");
    }

    [Fact]
    public void Update_Should_Throw_When_CapacityNotPositive()
    {
        var bin = CreateBin();

        var act = () => bin.Update(BinType.Picking, 0m, null, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BIN_CAPACITY_MUST_BE_POSITIVE");
    }

    [Theory]
    [InlineData(nameof(Bin.Block), BinStatus.Blocked)]
    [InlineData(nameof(Bin.SetUnderMaintenance), BinStatus.Maintenance)]
    [InlineData(nameof(Bin.MarkFull), BinStatus.Full)]
    [InlineData(nameof(Bin.Deactivate), BinStatus.Inactive)]
    public void StatusTransition_Should_ChangeStatus_And_UpdateAvailability(string methodName, BinStatus expectedStatus)
    {
        var bin = CreateBin();

        switch (methodName)
        {
            case nameof(Bin.Block): bin.Block(ActorId); break;
            case nameof(Bin.SetUnderMaintenance): bin.SetUnderMaintenance(ActorId); break;
            case nameof(Bin.MarkFull): bin.MarkFull(ActorId); break;
            case nameof(Bin.Deactivate): bin.Deactivate(ActorId); break;
        }

        bin.Status.Should().Be(expectedStatus);
        bin.IsAvailable.Should().BeFalse();
    }

    [Fact]
    public void Activate_Should_RestoreAvailability_FromAnyStatus()
    {
        var bin = CreateBin();
        bin.Block(ActorId);

        bin.Activate(ActorId);

        bin.Status.Should().Be(BinStatus.Active);
        bin.IsAvailable.Should().BeTrue();
    }

    [Fact]
    public void Delete_Should_Throw_When_NotInactive()
    {
        var bin = CreateBin();

        var act = () => bin.Delete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BIN_MUST_BE_INACTIVE_TO_DELETE");
    }

    [Fact]
    public void Delete_Should_Succeed_When_Inactive()
    {
        var bin = CreateBin();
        bin.Deactivate(ActorId);

        bin.Delete(ActorId);

        bin.IsDeleted.Should().BeTrue();
    }
}
