using System.Text.RegularExpressions;

namespace ERP.Modules.Purchase.Application.Common.Services;

/// <summary>Computes the next revision suffix for a document Code (e.g. "RFQ-000123" -> "RFQ-000123-R1" ->
/// "RFQ-000123-R2"), per RFQ's and Supplier Quotation's own "Revision" rules. A pure string computation, not
/// a state-transition invariant, hence Application layer. Shared across both features (extracted from RFQ's
/// original Rfqs-scoped copy during Supplier Quotation's implementation) rather than duplicated, since both
/// use the identical algorithm - still Purchase-module-internal, not promoted to a cross-module shared
/// library (module-boundary-standard.md).</summary>
public static partial class RevisionCodeGenerator
{
    [GeneratedRegex(@"^(?<root>.+)-R(?<n>\d+)$")]
    private static partial Regex RevisionSuffixPattern();

    public static string NextCode(string previousCode)
    {
        var match = RevisionSuffixPattern().Match(previousCode);
        if (match.Success)
        {
            var root = match.Groups["root"].Value;
            var nextNumber = int.Parse(match.Groups["n"].Value) + 1;
            return $"{root}-R{nextNumber}";
        }

        return $"{previousCode}-R1";
    }
}
