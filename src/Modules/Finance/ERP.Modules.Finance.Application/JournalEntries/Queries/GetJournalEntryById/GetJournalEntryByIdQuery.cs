using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Mapping;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;

namespace ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalEntryById;

public sealed record GetJournalEntryByIdQuery(Guid Id) : IQuery<JournalEntryDto>;

public sealed class GetJournalEntryByIdQueryHandler(IJournalEntryRepository journalEntryRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetJournalEntryByIdQuery, JournalEntryDto>
{
    public async Task<JournalEntryDto> Handle(GetJournalEntryByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var entry = await journalEntryRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("JournalEntry", request.Id);

        entry.EnsureBelongsToCompany(companyId);

        return entry.ToDto();
    }
}
