using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.DeactivateTaxAccountMapping;

public sealed record DeactivateTaxAccountMappingCommand(Guid Id) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxAccountMapping";
    public string Action => "Deactivate";
    public string? EntityId => Id.ToString();
}

public sealed class DeactivateTaxAccountMappingCommandHandler(ITaxAccountMappingRepository mappingRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivateTaxAccountMappingCommand>
{
    public async Task Handle(DeactivateTaxAccountMappingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to deactivate a Tax Account Mapping.");

        var mapping = await mappingRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("TaxAccountMapping", request.Id);
        mapping.EnsureBelongsToCompany(companyId);

        mapping.Deactivate(currentUser.UserId);
        mappingRepository.Update(mapping);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
