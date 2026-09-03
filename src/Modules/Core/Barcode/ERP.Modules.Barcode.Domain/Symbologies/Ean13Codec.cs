using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Domain.Symbologies;

public sealed record Ean13ValidationResult(bool IsValid, IReadOnlyCollection<string> Errors);

/// <summary>Pure, I/O-free EAN13 Mod-10 check digit computation/validation (Business Rule 5,
/// docs/specifications/usecases/core/BarcodeFoundation.md).</summary>
public static class Ean13Codec
{
    /// <summary>Accepts a 12-digit payload (check digit computed and appended) or a 13-digit value (its own
    /// check digit is verified, never silently recomputed/overwritten).</summary>
    public static string Generate(string payload)
    {
        if (string.IsNullOrEmpty(payload) || !payload.All(char.IsDigit))
        {
            throw new DomainException("EAN13_PAYLOAD_NOT_NUMERIC", "EAN13 payload must contain only digits.");
        }

        switch (payload.Length)
        {
            case 12:
                return payload + ComputeCheckDigit(payload);
            case 13:
            {
                var expected = ComputeCheckDigit(payload[..12]);
                if (payload[12] - '0' != expected)
                {
                    throw new DomainException("EAN13_CHECK_DIGIT_MISMATCH", "The supplied 13th digit does not match the computed EAN13 check digit.");
                }

                return payload;
            }

            default:
                throw new DomainException("EAN13_PAYLOAD_INVALID_LENGTH", "EAN13 payload must be exactly 12 or 13 digits.");
        }
    }

    public static Ean13ValidationResult Validate(string value)
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(value) || value.Length != 13)
        {
            errors.Add("EAN13_PAYLOAD_INVALID_LENGTH");
        }
        else if (!value.All(char.IsDigit))
        {
            errors.Add("EAN13_PAYLOAD_NOT_NUMERIC");
        }
        else if (ComputeCheckDigit(value[..12]) != value[12] - '0')
        {
            errors.Add("EAN13_CHECK_DIGIT_MISMATCH");
        }

        return new Ean13ValidationResult(errors.Count == 0, errors);
    }

    private static int ComputeCheckDigit(string twelveDigitPayload)
    {
        var sum = 0;
        for (var i = 0; i < 12; i++)
        {
            var digit = twelveDigitPayload[i] - '0';
            sum += digit * (i % 2 == 0 ? 1 : 3);
        }

        return (10 - sum % 10) % 10;
    }
}
