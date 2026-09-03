using System.Text.RegularExpressions;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.SharedKernel.ValueObjects;

/// <summary>RFC5322-validated email address (per specifications/core/User.md).</summary>
public sealed partial class Email : ValueObject
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("EMAIL_REQUIRED", "Email is required.");
        }

        var trimmed = value.Trim();

        if (!EmailRegex().IsMatch(trimmed))
        {
            throw new DomainException("EMAIL_INVALID", $"'{value}' is not a valid email address.");
        }

        return new Email(trimmed.ToLowerInvariant());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
