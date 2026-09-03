using ERP.Modules.Identity.Application.Users.Commands.CreateUser;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Moq;
using Xunit;

namespace ERP.Modules.Identity.UnitTests.Application;

public class CreateUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<ICurrentUserContext> _currentUser = new();
    private readonly IPasswordHasher _passwordHasher = new Domain.TestPasswordHasher();

    private CreateUserCommandHandler CreateHandler() =>
        new(_userRepository.Object, _passwordHasher, _unitOfWork.Object, _currentUser.Object);

    private static CreateUserCommand ValidCommand() => new(
        Guid.NewGuid(), "john.doe", "John Doe", "john@example.com", "P@ssw0rd123!", Guid.NewGuid(), Guid.NewGuid());

    [Fact]
    public async Task Handle_Should_CreateUser_And_SaveChanges_When_UserNameAndEmailAreFree()
    {
        _userRepository.Setup(r => r.UserNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), default)).ReturnsAsync(false);
        _userRepository.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(false);

        var handler = CreateHandler();
        var id = await handler.Handle(ValidCommand(), default);

        id.Should().NotBeEmpty();
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_UserNameAlreadyTaken()
    {
        _userRepository.Setup(r => r.UserNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), default)).ReturnsAsync(true);

        var handler = CreateHandler();
        var act = () => handler.Handle(ValidCommand(), default);

        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "USERNAME_TAKEN");
        _userRepository.Verify(r => r.Add(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Throw_When_EmailAlreadyTaken()
    {
        _userRepository.Setup(r => r.UserNameExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), default)).ReturnsAsync(false);
        _userRepository.Setup(r => r.EmailExistsAsync(It.IsAny<string>(), default)).ReturnsAsync(true);

        var handler = CreateHandler();
        var act = () => handler.Handle(ValidCommand(), default);

        (await act.Should().ThrowAsync<DomainException>()).Where(e => e.ErrorCode == "EMAIL_TAKEN");
    }
}
