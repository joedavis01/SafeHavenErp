using System.Globalization;
using Durablast.Erp.Domain.Constants;
using Durablast.Erp.Domain.Scanning;

namespace Durablast.Erp.Services.Scanning;

/// <summary>One normalized scan, classified.</summary>
public sealed record ScanToken(string Text, ScanCommandKind Kind, int? Quantity = null)
{
    public bool IsCommand => Kind != ScanCommandKind.Data;
}

/// <summary>Recognises the shared command barcodes (QTYn, ADD, RETURN, ACCEPT, CLEAR and their aliases).</summary>
public static class ScanCommandParser
{
    public static ScanToken Parse(string normalized)
    {
        ArgumentNullException.ThrowIfNull(normalized);
        var text = normalized.Trim();

        if (IsOneOf(CommandBarcodes.Add, text))
        {
            return new ScanToken(text, ScanCommandKind.Add);
        }

        if (IsOneOf(CommandBarcodes.Return, text))
        {
            return new ScanToken(text, ScanCommandKind.Return);
        }

        if (IsOneOf(CommandBarcodes.Accept, text))
        {
            return new ScanToken(text, ScanCommandKind.Accept);
        }

        if (IsOneOf(CommandBarcodes.Clear, text))
        {
            return new ScanToken(text, ScanCommandKind.Clear);
        }

        var prefix = CommandBarcodes.QuantityPrefix;
        if (text.Length > prefix.Length && text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            var digits = text.AsSpan(prefix.Length);
            if (IsAllDigits(digits))
            {
                return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity)
                       && quantity >= CommandBarcodes.MinQuantity
                       && quantity <= CommandBarcodes.MaxQuantity
                    ? new ScanToken(text, ScanCommandKind.Quantity, quantity)
                    : new ScanToken(text, ScanCommandKind.InvalidQuantity);
            }
        }

        return new ScanToken(text, ScanCommandKind.Data);
    }

    private static bool IsOneOf(IReadOnlyList<string> aliases, string text)
    {
        foreach (var alias in aliases)
        {
            if (string.Equals(alias, text, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsAllDigits(ReadOnlySpan<char> value)
    {
        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }
}
