using ERP.Modules.Purchase.Domain.Rfqs.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.Rfqs;

/// <summary>Create-time input for one derived RFQ line. The union-by-(ProductId, WarehouseId)-with-summed-
/// Quantity derivation algorithm itself lives in the Application layer (a pure computation over multiple
/// source Purchase Requests' lines, not a state-transition invariant); this aggregate only guards the
/// result - at least one line, no duplicate (ProductId, WarehouseId) pairs, positive quantities - exactly
/// like PurchaseRequestLine's own duplicate-product guard.</summary>
public sealed record RfqLineInput(Guid ProductId, string? Description, decimal Quantity, Guid WarehouseId);

/// <summary>
/// Aggregate Root. A formal request for price/terms offers from one or more Suppliers, sourced from one or
/// more already-Approved Purchase Requests. Never carries a price and never creates a purchase commitment -
/// see docs/specifications/usecases/purchase/RFQ.md for the full business-rule source. Lines and source
/// Purchase Request references are populated once, at Create (or Revision replay) - only Suppliers may be
/// mutated afterward (Draft-only), mirroring PurchaseRequest's own "private ctor + Create() factory, one
/// DomainEvent per transition" shape exactly.
/// </summary>
public sealed class Rfq : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<RfqLine> _lines = [];
    private readonly List<RfqSourceRequest> _sourceRequests = [];
    private readonly List<RfqSupplierInvitation> _suppliers = [];

    public string Code { get; private set; } = null!;

    public Guid? PreviousRfqId { get; private set; }

    public DateOnly ExpirationDate { get; private set; }

    public string? Remark { get; private set; }

    public RfqStatus Status { get; private set; }

    public IReadOnlyCollection<RfqLine> Lines => _lines.AsReadOnly();

    public IReadOnlyCollection<RfqSourceRequest> SourceRequests => _sourceRequests.AsReadOnly();

    public IReadOnlyCollection<RfqSupplierInvitation> Suppliers => _suppliers.AsReadOnly();

    private Rfq()
    {
    }

    private Rfq(
        Guid id, Guid tenantId, Guid companyId, string code, DateOnly expirationDate, string? remark,
        Guid? previousRfqId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        ExpirationDate = expirationDate;
        Remark = remark;
        PreviousRfqId = previousRfqId;
        Status = RfqStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Rfq Create(
        Guid tenantId, Guid companyId, string code, DateOnly expirationDate, DateOnly asOf, string? remark,
        IReadOnlyCollection<Guid> sourcePurchaseRequestIds, IReadOnlyCollection<RfqLineInput> lines,
        Guid createdBy, Guid? previousRfqId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("RFQ_CODE_REQUIRED", "RFQ code is required.");
        }

        if (expirationDate <= asOf)
        {
            throw new DomainException("RFQ_EXPIRATION_DATE_INVALID", "Expiration date must be in the future.");
        }

        if (sourcePurchaseRequestIds.Count == 0)
        {
            throw new BusinessRuleViolationException("RFQ_SOURCE_REQUEST_REQUIRED", "An RFQ requires at least one source Purchase Request.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("RFQ_NO_LINES", "An RFQ requires at least one line.");
        }

        if (lines.Select(l => (l.ProductId, l.WarehouseId)).Distinct().Count() != lines.Count)
        {
            throw new BusinessRuleViolationException("RFQ_LINE_DUPLICATE", "RFQ lines cannot repeat the same Product/Warehouse pair.");
        }

        var rfq = new Rfq(Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), expirationDate, remark?.Trim(), previousRfqId, createdBy);

        foreach (var purchaseRequestId in sourcePurchaseRequestIds)
        {
            rfq._sourceRequests.Add(new RfqSourceRequest(rfq.Id, purchaseRequestId));
        }

        foreach (var line in lines)
        {
            rfq._lines.Add(new RfqLine(rfq.Id, line.ProductId, line.Description, line.Quantity, line.WarehouseId));
        }

        rfq.RaiseDomainEvent(new RfqCreated(rfq.Id, tenantId, companyId, rfq.Code, previousRfqId));

        if (previousRfqId.HasValue)
        {
            rfq.RaiseDomainEvent(new RfqRevisionCreated(rfq.Id, previousRfqId.Value, rfq.Code));
        }

        return rfq;
    }

    public void InviteSupplier(Guid supplierId, DateTimeOffset invitedAt, Guid actorId)
    {
        EnsureDraft();

        if (_suppliers.Any(s => s.SupplierId == supplierId))
        {
            throw new BusinessRuleViolationException("RFQ_SUPPLIER_ALREADY_INVITED", "This Supplier has already been invited to the RFQ.");
        }

        _suppliers.Add(new RfqSupplierInvitation(Id, supplierId, invitedAt));
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqSupplierInvited(Id, supplierId));
    }

    public void RemoveSupplier(Guid supplierId, Guid actorId)
    {
        EnsureDraft();

        var invitation = _suppliers.FirstOrDefault(s => s.SupplierId == supplierId)
            ?? throw new BusinessRuleViolationException("RFQ_SUPPLIER_NOT_INVITED", "This Supplier has not been invited to the RFQ.");

        _suppliers.Remove(invitation);
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqSupplierRemoved(Id, supplierId));
    }

    public void Send(Guid actorId)
    {
        EnsureDraft();

        if (_suppliers.Count == 0)
        {
            throw new BusinessRuleViolationException("RFQ_NO_SUPPLIERS", "An RFQ requires at least one invited Supplier before it can be sent.");
        }

        Status = RfqStatus.Sent;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqSent(Id, TenantId, Code, _suppliers.Select(s => s.SupplierId).ToArray()));
    }

    public void Close(Guid actorId)
    {
        if (Status != RfqStatus.Sent)
        {
            throw new BusinessRuleViolationException("RFQ_INVALID_TRANSITION", "Only a Sent RFQ can be closed.");
        }

        Status = RfqStatus.Closed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqClosed(Id));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is not (RfqStatus.Draft or RfqStatus.Sent))
        {
            throw new BusinessRuleViolationException("RFQ_INVALID_TRANSITION", "Only a Draft or Sent RFQ can be cancelled.");
        }

        Status = RfqStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqCancelled(Id));
    }

    /// <summary>Lazily transitions a Sent RFQ whose Expiration Date has passed to Expired. Idempotent - a
    /// no-op when the RFQ is not Sent or not yet expired. Called by the Application layer before evaluating
    /// any other command's own guard clause, since no background sweep exists in this pass - see the BA
    /// spec's "RFQ Status Lifecycle" section.</summary>
    public void ApplyExpirationIfDue(DateOnly today, Guid actorId)
    {
        if (Status != RfqStatus.Sent || ExpirationDate >= today)
        {
            return;
        }

        Status = RfqStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqExpired(Id));
    }

    /// <summary>Marks this RFQ as superseded by a Revision. Available from anything past Draft (Sent,
    /// Closed, Expired, or already Cancelled) - revising a Draft makes no sense (the user just keeps
    /// editing the Draft itself). A superseded RFQ should not remain independently actionable, so it is
    /// always left Cancelled; re-cancelling an already-Cancelled RFQ is a no-op (no duplicate event).</summary>
    public void MarkSupersededByRevision(Guid actorId)
    {
        if (Status == RfqStatus.Draft)
        {
            throw new BusinessRuleViolationException("RFQ_REVISION_INVALID_SOURCE", "A Draft RFQ cannot be revised - continue editing it directly instead.");
        }

        if (Status == RfqStatus.Cancelled)
        {
            return;
        }

        Status = RfqStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfqCancelled(Id));
    }

    private void EnsureDraft()
    {
        if (Status != RfqStatus.Draft)
        {
            throw new BusinessRuleViolationException("RFQ_NOT_EDITABLE", "Only a Draft RFQ can be edited.");
        }
    }
}
