using System.Text;
using Durablast.Erp.Services.Options;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Services.Scanning;

/// <summary>
/// Cleans raw keyboard-wedge input: drops control characters, trims, and strips the workstation's
/// configured scanner prefix/suffix (case-insensitive). Case of the data itself is kept.
/// </summary>
public sealed class ScanInputNormalizer(IOptions<ScannerOptions> options)
{
    public string Normalize(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return string.Empty;
        }

        var text = RemoveControlCharacters(raw).Trim();
        var settings = options.Value;

        if (!string.IsNullOrEmpty(settings.Prefix) && text.StartsWith(settings.Prefix, StringComparison.OrdinalIgnoreCase))
        {
            text = text[settings.Prefix.Length..];
        }

        if (!string.IsNullOrEmpty(settings.Suffix) && text.EndsWith(settings.Suffix, StringComparison.OrdinalIgnoreCase))
        {
            text = text[..^settings.Suffix.Length];
        }

        return text.Trim();
    }

    private static string RemoveControlCharacters(string value)
    {
        if (!value.Any(char.IsControl))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            if (!char.IsControl(c))
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
