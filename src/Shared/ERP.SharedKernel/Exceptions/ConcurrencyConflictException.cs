namespace ERP.SharedKernel.Exceptions;

/// <summary>Thrown when an optimistic concurrency (Version/RowVersion) check fails.</summary>
public class ConcurrencyConflictException : DomainException
{
    public ConcurrencyConflictException(string entityName, object id)
        : base("CONCURRENCY_CONFLICT", $"{entityName} with id '{id}' was modified by another user. Reload and try again.")
    {
    }
}
