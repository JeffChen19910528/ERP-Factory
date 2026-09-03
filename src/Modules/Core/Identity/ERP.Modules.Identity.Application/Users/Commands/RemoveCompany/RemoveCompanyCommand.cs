using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Identity.Application.Users.Commands.RemoveCompany;

public sealed record RemoveCompanyCommand(Guid UserId, Guid CompanyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "RemoveCompany";
    public string? EntityId => UserId.ToString();
}

public sealed class RemoveCompanyCommandValidator : AbstractValidator<RemoveCompanyCommand>
{
    public RemoveCompanyCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CompanyId).NotEmpty();
    }
}

public sealed class RemoveCompanyCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RemoveCompanyCommand>
{
    public async Task Handle(RemoveCompanyCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new EntityNotFoundException("User", request.UserId);

        user.RemoveCompany(request.CompanyId, currentUser.UserId);
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
