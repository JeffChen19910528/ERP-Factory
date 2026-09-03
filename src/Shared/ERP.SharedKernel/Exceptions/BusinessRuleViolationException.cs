namespace ERP.SharedKernel.Exceptions;

/// <summary>Thrown when an operation is rejected by a documented business rule (e.g. invalid state transition).</summary>
public class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string errorCode, string message)
        : base(errorCode, message)
    {
    }
}
