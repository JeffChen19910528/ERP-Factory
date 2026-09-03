using ERP.BuildingBlocks.Application.Auditing;
using ERP.Modules.Audit.Application.AuditLogs.EventHandlers;
using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Moq;
using Xunit;

namespace ERP.Modules.Audit.UnitTests.Application;

public class AuditEntryRequestedHandlerTests
{
    private readonly Mock<IAuditLogRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task Handle_Should_PersistAuditLog_And_SaveChanges()
    {
        var handler = new AuditEntryRequestedHandler(_repository.Object, _unitOfWork.Object);
        var notification = new AuditEntryRequested(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "jane.doe", "Sales", "SalesOrder", "SO-1", "Create", DateTimeOffset.UtcNow);

        await handler.Handle(notification, default);

        _repository.Verify(r => r.Add(It.Is<AuditLog>(a =>
            a.ModuleName == "Sales" && a.EntityName == "SalesOrder" && a.Action == "Create")), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }
}
