using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Barcode.Domain.Symbologies;

/// <summary>The real GS1-128 "Group Separator" (ASCII 0x1D) - terminates a variable-length element only
/// when another element follows it in the same element string (Business Rule 6).</summary>
public sealed record Gs1ComposedValue(string RawValue, string DisplayValue);

public sealed record Gs1ParsedValue(IReadOnlyDictionary<string, string> Fields, bool IsValid, IReadOnlyCollection<string> Errors);

/// <summary>Pure, I/O-free GS1 element-string compose/parse against
/// Gs1ApplicationIdentifierCatalog's fixed 7-entry subset (Business Rules 2 and 6,
/// docs/specifications/usecases/core/BarcodeFoundation.md).</summary>
public static class Gs1Codec
{
    public const char GroupSeparator = (char)0x1D;

    public static Gs1ComposedValue Compose(IReadOnlyCollection<Gs1ElementDefinition> elements, IReadOnlyDictionary<string, string> fieldValues)
    {
        var ordered = elements.OrderBy(e => e.Order).Where(e => fieldValues.ContainsKey(e.FieldName)).ToList();

        var raw = new System.Text.StringBuilder();
        var display = new System.Text.StringBuilder();

        for (var i = 0; i < ordered.Count; i++)
        {
            var element = ordered[i];
            var value = fieldValues[element.FieldName];
            var isLast = i == ordered.Count - 1;

            raw.Append(element.ApplicationIdentifier).Append(value);
            display.Append('(').Append(element.ApplicationIdentifier).Append(')').Append(value);

            if (!element.IsFixedLength && !isLast)
            {
                raw.Append(GroupSeparator);
                display.Append("<GS>");
            }
        }

        return new Gs1ComposedValue(raw.ToString(), display.ToString());
    }

    public static Gs1ParsedValue Parse(string rawValue)
    {
        var fields = new Dictionary<string, string>();
        var errors = new List<string>();
        var position = 0;

        while (position < rawValue.Length)
        {
            if (position + 2 > rawValue.Length)
            {
                errors.Add("GS1_ELEMENT_STRING_TRUNCATED");
                break;
            }

            var ai = rawValue.Substring(position, 2);
            if (!Gs1ApplicationIdentifierCatalog.IsSupported(ai))
            {
                throw new DomainException("GS1_APPLICATION_IDENTIFIER_UNSUPPORTED", $"Application Identifier '{ai}' is not in this platform's supported GS1 AI subset.");
            }

            var definition = Gs1ApplicationIdentifierCatalog.Get(ai);
            position += 2;

            string value;
            if (definition.IsFixedLength)
            {
                var length = definition.FixedLength!.Value;
                if (position + length > rawValue.Length)
                {
                    errors.Add("GS1_ELEMENT_STRING_TRUNCATED");
                    break;
                }

                value = rawValue.Substring(position, length);
                position += length;
            }
            else
            {
                var separatorIndex = rawValue.IndexOf(GroupSeparator, position);
                var end = separatorIndex == -1 ? rawValue.Length : separatorIndex;
                value = rawValue[position..end];
                position = separatorIndex == -1 ? rawValue.Length : separatorIndex + 1;
            }

            fields[definition.Name] = value;
        }

        return new Gs1ParsedValue(fields, errors.Count == 0, errors);
    }
}
