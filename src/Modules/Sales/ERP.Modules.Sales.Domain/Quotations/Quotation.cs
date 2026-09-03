using ERP.Modules.Sales.Domain.Quotations.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Sales.Domain.Quotations;

/// <summary>
/// Aggregate Root. "A quotation is not a legal commitment... does not reserve inventory... can
/// generate multiple revisions" (docs/knowledge/sales/sales-domain-knowledge.md). Follows the
/// reference shape established by src/Modules/MasterData/Customer (private ctor + Create() factory,
/// enum Status with explicit transitions, owned child collection, one DomainEvent per transition).
/// No formal specification file exists for Quotation - business rules are inferred from
/// docs/specifications/usecases/sales/CreateSalesOrder.md (the closest analogous use case) and
/// docs/knowledge/sales/sales-domain-knowledge.md, documented in the module README.
/// </summary>
public sealed class Quotation : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<QuotationLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid CustomerId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid CurrencyId { get; private set; }

    public decimal ExchangeRate { get; private set; }

    public DateOnly QuotationDate { get; private set; }

    public DateOnly ExpiryDate { get; private set; }

    public Guid? SalespersonId { get; private set; }

    public Guid? DepartmentId { get; private set; }

    public string? Remark { get; private set; }

    public QuotationStatus Status { get; private set; }

    public Guid? ConvertedSalesOrderId { get; private set; }

    /// <summary>Set by AttachWorkflowInstance once Submit has started an approval instance in the
    /// Workflow module (per docs/specifications/workflows/ApprovalWorkflow.md). Used to correlate an
    /// incoming ApprovalOutcomeAnnounced notification back to this Quotation - see the module README's
    /// "Workflow integration" section.</summary>
    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<QuotationLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.LineTotal);

    private Quotation()
    {
    }

    private Quotation(
        Guid id, Guid tenantId, Guid companyId, string code, Guid customerId, Guid warehouseId, Guid currencyId,
        decimal exchangeRate, DateOnly quotationDate, DateOnly expiryDate, Guid? salespersonId, Guid? departmentId,
        string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        CustomerId = customerId;
        WarehouseId = warehouseId;
        CurrencyId = currencyId;
        ExchangeRate = exchangeRate;
        QuotationDate = quotationDate;
        ExpiryDate = expiryDate;
        SalespersonId = salespersonId;
        DepartmentId = departmentId;
        Remark = remark;
        Status = QuotationStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Quotation Create(
        Guid tenantId, Guid companyId, string code, Guid customerId, Guid warehouseId, Guid currencyId,
        decimal exchangeRate, DateOnly quotationDate, DateOnly expiryDate, Guid? salespersonId, Guid? departmentId,
        string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("QUOTATION_CODE_REQUIRED", "Quotation code is required.");
        }

        if (exchangeRate <= 0)
        {
            throw new DomainException("QUOTATION_EXCHANGE_RATE_INVALID", "Exchange rate must be greater than zero.");
        }

        if (expiryDate < quotationDate)
        {
            throw new DomainException("QUOTATION_EXPIRY_BEFORE_DATE", "Expiry date cannot be before the quotation date.");
        }

        var quotation = new Quotation(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), customerId, warehouseId, currencyId,
            exchangeRate, quotationDate, expiryDate, salespersonId, departmentId, remark?.Trim(), createdBy);

        quotation.RaiseDomainEvent(new QuotationCreated(quotation.Id, tenantId, companyId, quotation.Code, customerId));
        return quotation;
    }

    public void AddLine(
        Guid productId, decimal quantity, decimal unitPrice, decimal discountPercentage, Guid? taxProfileId,
        string? remark, Guid actorId)
    {
        EnsureEditable();

        if (_lines.Any(l => l.ProductId == productId))
        {
            throw new BusinessRuleViolationException("QUOTATION_PRODUCT_DUPLICATE", "Products cannot repeat on a Quotation.");
        }

        _lines.Add(new QuotationLine(Id, productId, quantity, unitPrice, discountPercentage, taxProfileId, remark));
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("QUOTATION_NO_LINES", "A Quotation requires at least one line to be submitted.");
        }

        Status = QuotationStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request, so this Quotation can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != QuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("QUOTATION_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted quotation.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Approve/Reject are no longer invoked directly from the API - they are applied by
    /// QuotationWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// Quotation's WorkflowInstanceId (docs/specifications/workflows/ApprovalWorkflow.md: "Business
    /// modules... never implement approval state transitions themselves"). The methods remain public on
    /// the aggregate because that handler lives in the Application layer, not inside this class.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != QuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("QUOTATION_INVALID_TRANSITION", "Only a Submitted quotation can be approved.");
        }

        Status = QuotationStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationApproved(Id));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != QuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("QUOTATION_INVALID_TRANSITION", "Only a Submitted quotation can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("QUOTATION_REJECT_REASON_REQUIRED", "A reason is required to reject a quotation.");
        }

        Status = QuotationStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationRejected(Id, reason.Trim()));
    }

    /// <summary>Marks this Quotation as converted. The actual SalesOrder is created by the Application
    /// layer's ConvertQuotationToSalesOrder handler, copying header/lines across the aggregate boundary -
    /// Quotation and SalesOrder are separate aggregates/transactions per module-boundary-standard.md's
    /// "One Aggregate, One Transaction" rule.</summary>
    public void MarkConverted(Guid salesOrderId, Guid actorId)
    {
        if (Status != QuotationStatus.Approved)
        {
            throw new BusinessRuleViolationException("QUOTATION_INVALID_TRANSITION", "Only an Approved quotation can be converted.");
        }

        Status = QuotationStatus.Converted;
        ConvertedSalesOrderId = salesOrderId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationConverted(Id, salesOrderId));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is QuotationStatus.Converted or QuotationStatus.Cancelled)
        {
            throw new BusinessRuleViolationException("QUOTATION_INVALID_TRANSITION", "A Converted or already Cancelled quotation cannot be cancelled.");
        }

        Status = QuotationStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationCancelled(Id));
    }

    public void ExpireIfPastDue(DateOnly asOf, Guid actorId)
    {
        if (Status is not (QuotationStatus.Draft or QuotationStatus.Submitted or QuotationStatus.Approved))
        {
            return;
        }

        if (asOf <= ExpiryDate)
        {
            return;
        }

        Status = QuotationStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new QuotationExpired(Id));
    }

    private void EnsureEditable()
    {
        if (Status != QuotationStatus.Draft)
        {
            throw new BusinessRuleViolationException("QUOTATION_NOT_EDITABLE", "Only a Draft quotation can be edited.");
        }
    }
}
