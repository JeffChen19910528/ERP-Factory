using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Mapping;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.GetSupplierNoteById;

public sealed record GetSupplierNoteByIdQuery(Guid Id) : IQuery<SupplierNoteDto>;

public sealed class GetSupplierNoteByIdQueryHandler(ISupplierNoteRepository noteRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetSupplierNoteByIdQuery, SupplierNoteDto>
{
    public async Task<SupplierNoteDto> Handle(GetSupplierNoteByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var note = await noteRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierNote", request.Id);

        note.EnsureBelongsToCompany(companyId);

        return note.ToDto();
    }
}
