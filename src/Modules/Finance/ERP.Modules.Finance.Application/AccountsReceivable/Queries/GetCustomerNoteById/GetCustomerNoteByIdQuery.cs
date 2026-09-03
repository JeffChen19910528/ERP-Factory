using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Mapping;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerNoteById;

public sealed record GetCustomerNoteByIdQuery(Guid Id) : IQuery<CustomerNoteDto>;

public sealed class GetCustomerNoteByIdQueryHandler(ICustomerNoteRepository noteRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCustomerNoteByIdQuery, CustomerNoteDto>
{
    public async Task<CustomerNoteDto> Handle(GetCustomerNoteByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var note = await noteRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CustomerNote", request.Id);

        note.EnsureBelongsToCompany(companyId);

        return note.ToDto();
    }
}
