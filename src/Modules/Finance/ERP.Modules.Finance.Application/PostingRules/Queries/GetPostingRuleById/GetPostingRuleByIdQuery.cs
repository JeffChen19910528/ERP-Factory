using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.PostingRules.Dtos;
using ERP.Modules.Finance.Application.PostingRules.Mapping;
using ERP.Modules.Finance.Application.PostingRules.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using DomainException = global::ERP.SharedKernel.Exceptions.DomainException;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;

namespace ERP.Modules.Finance.Application.PostingRules.Queries.GetPostingRuleById;

public sealed record GetPostingRuleByIdQuery(Guid Id) : IQuery<PostingRuleDto>;

public sealed class GetPostingRuleByIdQueryHandler(IPostingRuleRepository postingRuleRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPostingRuleByIdQuery, PostingRuleDto>
{
    public async Task<PostingRuleDto> Handle(GetPostingRuleByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rule = await postingRuleRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("PostingRule", request.Id);

        rule.EnsureBelongsToCompany(companyId);

        return rule.ToDto();
    }
}
