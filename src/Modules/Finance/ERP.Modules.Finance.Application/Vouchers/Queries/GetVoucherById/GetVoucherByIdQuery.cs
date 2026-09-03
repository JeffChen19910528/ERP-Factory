using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Mapping;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.Application.Vouchers.Queries.GetVoucherById;

public sealed record GetVoucherByIdQuery(Guid Id) : IQuery<VoucherDto>;

public sealed class GetVoucherByIdQueryHandler(IVoucherRepository voucherRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetVoucherByIdQuery, VoucherDto>
{
    public async Task<VoucherDto> Handle(GetVoucherByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var voucher = await voucherRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("Voucher", request.Id);

        voucher.EnsureBelongsToCompany(companyId);

        return voucher.ToDto();
    }
}
