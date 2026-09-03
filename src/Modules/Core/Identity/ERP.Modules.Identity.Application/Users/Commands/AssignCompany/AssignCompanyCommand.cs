using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Identity.Application.Users.Commands.AssignCompany;

public sealed record AssignCompanyCommand(Guid UserId, Guid CompanyId, bool IsDefault) : ICommand, IAuditableCommand
{
    public string ModuleName => "Identity";
    public string EntityName => "User";
    public string Action => "AssignCompany";
    public string? EntityId => UserId.ToString();
}

public sealed class AssignCompanyCommandValidator : AbstractValidator<AssignCompanyCommand>
{
    public AssignCompanyCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CompanyId).NotEmpty();
    }
}

public sealed class AssignCompanyCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AssignCompanyCommand>
{
    public async Task Handle(AssignCompanyCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new EntityNotFoundException("User", request.UserId);

        user.AssignCompany(request.CompanyId, request.IsDefault, currentUser.UserId);
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
