using ERP.Modules.Attachment.Domain.Attachments;
using ERP.Modules.Attachment.Domain.Attachments.Events;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Attachment.UnitTests.Domain;

public class AttachmentFileTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static AttachmentFile CreateAttachment(string entityType = "Purchase.Rfq") =>
        AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, entityType, Guid.NewGuid(),
            "quote.pdf", "Supplier quote", "tenant/company/id/1/content.pdf", "application/pdf",
            1024, "abc123hash", ActorId, DateTimeOffset.UtcNow);

    [Fact]
    public void Upload_Should_CreateAttachment_WithVersionOne()
    {
        var attachment = CreateAttachment();

        attachment.CurrentVersionNumber.Should().Be(1);
        attachment.Versions.Should().ContainSingle();
        attachment.CurrentVersion.VersionNumber.Should().Be(1);
        attachment.DomainEvents.Should().ContainSingle(e => e is AttachmentUploaded);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Upload_Should_Throw_When_EntityTypeMissing(string entityType)
    {
        var act = () => CreateAttachment(entityType);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Upload_Should_Throw_When_EntityIdEmpty()
    {
        var act = () => AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, "Purchase.Rfq", Guid.Empty,
            "quote.pdf", null, "ref", "application/pdf", 1024, "hash", ActorId, DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Upload_Should_Throw_When_ContentEmpty()
    {
        var act = () => AttachmentFile.Upload(
            Guid.NewGuid(), TenantId, CompanyId, "Purchase.Rfq", Guid.NewGuid(),
            "quote.pdf", null, "ref", "application/pdf", 0, "hash", ActorId, DateTimeOffset.UtcNow);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddVersion_Should_IncrementVersionNumber_AndUpdateFileName()
    {
        var attachment = CreateAttachment();

        var versionNumber = attachment.AddVersion("quote-v2.pdf", "ref/2", "application/pdf", 2048, "hash2", ActorId, DateTimeOffset.UtcNow);

        versionNumber.Should().Be(2);
        attachment.CurrentVersionNumber.Should().Be(2);
        attachment.FileName.Should().Be("quote-v2.pdf");
        attachment.Versions.Should().HaveCount(2);
        attachment.DomainEvents.Should().Contain(e => e is AttachmentVersionAdded);
    }

    [Fact]
    public void AddVersion_Should_Throw_When_AttachmentDeleted()
    {
        var attachment = CreateAttachment();
        attachment.Delete(ActorId);

        var act = () => attachment.AddVersion("v2.pdf", "ref/2", "application/pdf", 2048, "hash2", ActorId, DateTimeOffset.UtcNow);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Fact]
    public void GetVersion_Should_ReturnCurrentVersion_When_VersionNumberNull()
    {
        var attachment = CreateAttachment();
        attachment.AddVersion("v2.pdf", "ref/2", "application/pdf", 2048, "hash2", ActorId, DateTimeOffset.UtcNow);

        attachment.GetVersion(null).VersionNumber.Should().Be(2);
        attachment.GetVersion(1).VersionNumber.Should().Be(1);
    }

    [Fact]
    public void GetVersion_Should_Throw_When_VersionDoesNotExist()
    {
        var attachment = CreateAttachment();

        var act = () => attachment.GetVersion(99);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void Delete_Should_SoftDelete_AndRaiseEvent()
    {
        var attachment = CreateAttachment();

        attachment.Delete(ActorId);

        attachment.IsDeleted.Should().BeTrue();
        attachment.DeletedBy.Should().Be(ActorId);
        attachment.DomainEvents.Should().Contain(e => e is AttachmentDeleted);
    }

    [Fact]
    public void Delete_Should_Throw_When_AlreadyDeleted()
    {
        var attachment = CreateAttachment();
        attachment.Delete(ActorId);

        var act = () => attachment.Delete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>();
    }

    [Theory]
    [InlineData("Purchase.Rfq")]
    [InlineData("Purchase.SupplierQuotation")]
    [InlineData("Purchase.PurchaseOrder")]
    [InlineData("Purchase.GoodsReceipt")]
    [InlineData("Purchase.PurchaseReturn")]
    [InlineData("Sales.SalesOrder")]
    [InlineData("MasterData.Customer")]
    [InlineData("MasterData.Supplier")]
    [InlineData("WarehouseManagement.Bin")]
    [InlineData("WarehouseManagement.WarehouseTask")]
    public void Upload_Should_Accept_AnyConsumingModuleEntityType(string entityType)
    {
        var attachment = CreateAttachment(entityType);

        attachment.EntityType.Should().Be(entityType);
    }
}
