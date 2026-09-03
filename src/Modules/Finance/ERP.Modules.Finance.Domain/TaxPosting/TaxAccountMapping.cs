using ERP.Modules.Finance.Domain.TaxPosting.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.TaxPosting;

/// <summary>
/// Aggregate Root. Company-owned Finance configuration mapping an existing Tax master-data
/// <see cref="TaxProfileId"/> + <see cref="TaxDirection"/> to an existing Chart-of-Accounts <see cref="AccountId"/>
/// (an ordinary GL Account - no new master data, the same "reuse the Chart of Accounts" rule
/// RevaluationRun.ExchangeGainAccountId/ExchangeLossAccountId already established for Exchange Difference).
///
/// This is NOT a duplicate of Tax master data: it never stores a Code/Name/Rate, only the GL routing decision
/// Tax master data itself deliberately does not carry. One Tax Profile may have up to two mappings - one Input
/// (tax-receivable) and one Output (tax-payable) - enforced by the unique index on
/// (CompanyId, TaxProfileId, Direction).
/// </summary>
public sealed class TaxAccountMapping : CompanyOwnedAggregateRoot<Guid>
{
    public Guid TaxProfileId { get; private set; }

    public TaxDirection Direction { get; private set; }

    public Guid AccountId { get; private set; }

    public bool IsActive { get; private set; }

    private TaxAccountMapping()
    {
    }

    private TaxAccountMapping(Guid id, Guid tenantId, Guid companyId, Guid taxProfileId, TaxDirection direction, Guid accountId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        TaxProfileId = taxProfileId;
        Direction = direction;
        AccountId = accountId;
        IsActive = true;
        MarkCreated(createdBy);
    }

    public static TaxAccountMapping Create(Guid tenantId, Guid companyId, Guid taxProfileId, TaxDirection direction, Guid accountId, Guid createdBy)
    {
        if (taxProfileId == Guid.Empty)
        {
            throw new DomainException("TAX_ACCOUNT_MAPPING_TAX_PROFILE_REQUIRED", "A Tax Profile is required.");
        }

        if (accountId == Guid.Empty)
        {
            throw new DomainException("TAX_ACCOUNT_MAPPING_ACCOUNT_REQUIRED", "A GL Account is required.");
        }

        var mapping = new TaxAccountMapping(Guid.NewGuid(), tenantId, companyId, taxProfileId, direction, accountId, createdBy);
        mapping.RaiseDomainEvent(new TaxAccountMappingCreated(mapping.Id, tenantId, companyId, taxProfileId, direction));
        return mapping;
    }

    public void UpdateAccount(Guid accountId, Guid actorId)
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("TAX_ACCOUNT_MAPPING_ACCOUNT_REQUIRED", "A GL Account is required.");
        }

        AccountId = accountId;
        MarkUpdated(actorId);
    }

    public void Activate(Guid actorId)
    {
        IsActive = true;
        MarkUpdated(actorId);
    }

    public void Deactivate(Guid actorId)
    {
        IsActive = false;
        MarkUpdated(actorId);
    }
}
