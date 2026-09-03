using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.Rfqs;

/// <summary>
/// Owned child entity - one row per Supplier invited to this Rfq. SupplierId is a plain Guid, validated at
/// invitation time via ISupplierValidationService (Application layer), never a cross-schema foreign key
/// (module-boundary-standard.md - Purchase may Read Supplier, never own it).
/// </summary>
public sealed class RfqSupplierInvitation : Entity<Guid>
{
    public Guid RfqId { get; private set; }

    public Guid SupplierId { get; private set; }

    public DateTimeOffset InvitedAt { get; private set; }

    private RfqSupplierInvitation()
    {
    }

    internal RfqSupplierInvitation(Guid rfqId, Guid supplierId, DateTimeOffset invitedAt)
        : base(Guid.NewGuid())
    {
        RfqId = rfqId;
        SupplierId = supplierId;
        InvitedAt = invitedAt;
    }
}
