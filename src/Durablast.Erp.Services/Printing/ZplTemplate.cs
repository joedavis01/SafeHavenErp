using System.Text.RegularExpressions;

namespace Durablast.Erp.Services.Printing;

/// <summary>
/// Fills {Token} parameters in a stored ZPL template (same token style as tblLabels).
/// Phase 1's LabelService builds on this.
/// </summary>
public static partial class ZplTemplate
{
    [GeneratedRegex(@"\{(?<token>[A-Za-z0-9_]+)\}")]
    private static partial Regex TokenPattern();

    /// <summary>Distinct token names in the order they first appear.</summary>
    public static IReadOnlyList<string> FindTokens(string template)
    {
        ArgumentNullException.ThrowIfNull(template);
        return TokenPattern().Matches(template)
            .Select(m => m.Groups["token"].Value)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Replaces each {Token} with its value. Tokens with no value are left as written so a test print shows
    /// what's missing. ZPL control characters (^ and ~) are removed from values so data can't break the label.
    /// </summary>
    public static string Render(string template, IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(values);

        return TokenPattern().Replace(template, match =>
            values.TryGetValue(match.Groups["token"].Value, out var value)
                ? Sanitize(value)
                : match.Value);
    }

    internal static string Sanitize(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Replace("^", string.Empty).Replace("~", string.Empty);
}

/// <summary>Built-in label for Help → Print test label (2" × 1" at 203 dpi).</summary>
public static class ZplTestLabel
{
    public const string Template = """
        ^XA
        ^CI28
        ^PW406
        ^LL203
        ^FO20,15^A0N,30,30^FDDurablast ERP test label^FS
        ^FO20,52^A0N,22,22^FD{Workstation}  {Printer}^FS
        ^FO20,80^A0N,22,22^FD{Timestamp}^FS
        ^FO20,110^BY2^BCN,60,Y,N,N^FDTEST-0001^FS
        ^XZ
        """;
}
