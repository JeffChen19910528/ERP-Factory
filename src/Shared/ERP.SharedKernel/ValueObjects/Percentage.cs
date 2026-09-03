using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.SharedKernel.ValueObjects;

/// <summary>
/// A validated 0-100 percentage (discounts, tax-inclusive splits, etc.). Introduced for the Sales
/// Order feature's discount fields (docs/rules/sales/discount.rule.md, docs/metadata/document-types/
/// sales-order.metadata.md's Discount Rules) - the first Value Object used outside Identity's Email.
/// Mapped via EF Core's HasConversion (not OwnsOne) so it stores as a single plain column, same shape
/// as the raw decimal it replaces.
/// </summary>
public sealed class Percentage : ValueObject
{
    public decimal Value { get; }

    private Percentage(decimal value) => Value = value;

    public static Percentage Create(decimal value)
    {
        if (value is < 0 or > 100)
        {
            throw new DomainException("PERCENTAGE_OUT_OF_RANGE", "A percentage must be between 0 and 100.");
        }

        return new Percentage(value);
    }

    public static Percentage Zero => new(0m);

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value.ToString("0.##");
}
