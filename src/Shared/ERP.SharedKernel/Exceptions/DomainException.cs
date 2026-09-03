namespace ERP.SharedKernel.Exceptions;

/// <summary>Thrown when an Aggregate business rule or invariant is violated.</summary>
public class DomainException : Exception
{
    public string ErrorCode { get; }

    public DomainException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }
}
