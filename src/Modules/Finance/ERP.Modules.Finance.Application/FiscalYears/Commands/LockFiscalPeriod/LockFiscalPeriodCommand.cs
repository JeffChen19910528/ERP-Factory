using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Commands.LockFiscalPeriod;

public sealed record LockFiscalPeriodCommand(Guid FiscalYearId, Guid FiscalPeriodId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FiscalPeriod";
    public string Action => "Lock";
    public string? EntityId => FiscalPeriodId.ToString();
}

public sealed class LockFiscalPeriodCommandValidator : AbstractValidator<LockFiscalPeriodCommand>
{
    public LockFiscalPeriodCommandValidator()
    {
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class LockFiscalPeriodCommandHandler(
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<LockFiscalPeriodCommand>
{
    public async Task Handle(LockFiscalPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);
        fiscalYear.LockFiscalPeriod(request.FiscalPeriodId, currentUser.UserId);

        fiscalYearRepository.Update(fiscalYear);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
